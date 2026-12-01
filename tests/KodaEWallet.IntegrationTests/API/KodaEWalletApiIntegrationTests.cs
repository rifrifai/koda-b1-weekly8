using System;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KodaEWallet.Application.DTOs.Auth;
using KodaEWallet.Application.DTOs.Payments;
using KodaEWallet.Application.DTOs.TopUps;
using KodaEWallet.Application.DTOs.Wallets;
using KodaEWallet.IntegrationTests.Infrastucture;

namespace KodaEWallet.IntegrationTests.API;

public class KodaEWalletApiIntegrationTests(KodaEWalletWebAppFactory factory) : IClassFixture<KodaEWalletWebAppFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private async Task<string> LoginAsAsync(string identifier, string password)
	{
		var res = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
		{
			Identifier = identifier,
			Password = password
		});
		res.EnsureSuccessStatusCode();
		var auth = await res.Content.ReadFromJsonAsync<AuthResponse>();
		return auth!.AccessToken;
	}
    private HttpRequestMessage AuthorizedRequest(
        HttpMethod method, 
        string url, 
        string token, 
        object? body = null, 
        string? idempotencyKey = null)
	{
		var req = new HttpRequestMessage(method, url);
		req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
		if (!string.IsNullOrWhiteSpace(idempotencyKey))
		{
			req.Headers.Add("Idempotency-Key", idempotencyKey);
		}
		if (body is not null)
		{
			req.Content = JsonContent.Create(body);
		}
		return req;
	}

    [Fact]
	public async Task HealthEndpoint_ReturnsOkWithDatabaseAndCorrelationId()
	{
		var response = await _client.GetAsync("/health");

		Assert.Equal(HttpStatusCode.OK, response.StatusCode);
		Assert.True(response.Headers.Contains("X-Correlation-ID"));

		using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
		Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
		Assert.Equal("Healthy", doc.RootElement.GetProperty("checks").GetProperty("database").GetProperty("status").GetString());
	}

	[Fact]
	public async Task AuthAndRbac_EnforcesRoleBoundariesAndSuspendedAccount()
	{
		// 401
		var unauth = await _client.GetAsync("/api/v1/wallets/me");
		Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

		// 403
		string customerToken = await LoginAsAsync("nadia", KodaEWalletWebAppFactory.TestCustomerPassword);
		var forbidden = await _client.SendAsync(AuthorizedRequest(HttpMethod.Get, "/api/v1/users", customerToken));
		Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

		// 403
		var suspendedLogin = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
		{
			Identifier = "hendra",
			Password = KodaEWalletWebAppFactory.TestCustomerPassword
		});
		Assert.Equal(HttpStatusCode.Forbidden, suspendedLogin.StatusCode);

		// 200
		string adminToken = await LoginAsAsync("admin", KodaEWalletWebAppFactory.TestAdminPassword);
		var summary = await _client.SendAsync(AuthorizedRequest(HttpMethod.Get, "/api/v1/users/summary", adminToken));
		Assert.Equal(HttpStatusCode.OK, summary.StatusCode);
	}

	[Fact]
	public async Task TopUpAndTransferFlow_UpdatesBalancesAndHandlesInsufficientBalance()
	{
		string token = await LoginAsAsync("rina", KodaEWalletWebAppFactory.TestCustomerPassword);

		var initialRes = await _client.SendAsync(AuthorizedRequest(HttpMethod.Get, "/api/v1/wallets/me", token));
		var initialWallet = await initialRes.Content.ReadFromJsonAsync<WalletResponse>();
		Assert.NotNull(initialWallet);

		var topUpReq = await _client.SendAsync(AuthorizedRequest(
			HttpMethod.Post,
			"/api/v1/wallets/me/topups",
			token,
			new CreateTopUpRequest { Amount = 200_000m, PaymentMethodCode = "QRIS", Description = "Test topup" },
			idempotencyKey: $"topup-req-{Guid.NewGuid():N}"));
		Assert.Equal(HttpStatusCode.OK, topUpReq.StatusCode);
		var createdTopUp = await topUpReq.Content.ReadFromJsonAsync<TopUpResponse>();

		var confirmRes = await _client.SendAsync(AuthorizedRequest(
			HttpMethod.Post,
			$"/api/v1/topups/{createdTopUp!.TopUpRequestId}/confirm",
			token,
			idempotencyKey: $"topup-confirm-{Guid.NewGuid():N}"));
		Assert.Equal(HttpStatusCode.OK, confirmRes.StatusCode);
		var confirmed = await confirmRes.Content.ReadFromJsonAsync<TopUpConfirmResponse>();
		Assert.Equal(initialWallet!.Balance + 200_000m, confirmed!.BalanceAfter);

		var tooMuchRes = await _client.SendAsync(AuthorizedRequest(
			HttpMethod.Post,
			"/api/v1/transfers",
			token,
			new TransferRequest { ReceiverWalletNumber = "WAL002", Amount = 99_999_999m, Description = "Over limit" }));
		Assert.Equal(HttpStatusCode.UnprocessableEntity, tooMuchRes.StatusCode);
		using var problemDoc = JsonDocument.Parse(await tooMuchRes.Content.ReadAsStringAsync());
		Assert.True(problemDoc.RootElement.TryGetProperty("correlationId", out _));
	}

	[Fact]
	public async Task Idempotency_ReplaysIdenticalTransferWithoutDoubleDebit_AndRejectsDifferentPayload()
	{
		string token = await LoginAsAsync("nadia", KodaEWalletWebAppFactory.TestCustomerPassword);

		var beforeRes = await _client.SendAsync(AuthorizedRequest(HttpMethod.Get, "/api/v1/wallets/me", token));
		var beforeWallet = await beforeRes.Content.ReadFromJsonAsync<WalletResponse>();

		string idemKey = $"trf-idem-{Guid.NewGuid():N}";
		var payload = new TransferRequest
		{
			ReceiverWalletNumber = "WAL002",
			Amount = 25_000m,
			Description = "Idempotent transfer test"
		};

		// 1st request -> executes transfer
		var first = await _client.SendAsync(AuthorizedRequest(HttpMethod.Post, "/api/v1/transfers", token, payload, idemKey));
		Assert.Equal(HttpStatusCode.OK, first.StatusCode);
		var firstBody = await first.Content.ReadFromJsonAsync<TransferResponse>();

		// 2nd identical request with same Idempotency-Key -> replayed, no double debit!
		var second = await _client.SendAsync(AuthorizedRequest(HttpMethod.Post, "/api/v1/transfers", token, payload, idemKey));
		Assert.Equal(HttpStatusCode.OK, second.StatusCode);
		Assert.True(second.Headers.Contains("X-Idempotent-Replayed"));
		var secondBody = await second.Content.ReadFromJsonAsync<TransferResponse>();
		Assert.Equal(firstBody!.ReferenceNo, secondBody!.ReferenceNo);

		// Verify balance only deducted once
		var afterRes = await _client.SendAsync(AuthorizedRequest(HttpMethod.Get, "/api/v1/wallets/me", token));
		var afterWallet = await afterRes.Content.ReadFromJsonAsync<WalletResponse>();
		Assert.Equal(beforeWallet!.Balance - 25_000m, afterWallet!.Balance);

		// 3rd request with same Idempotency-Key but DIFFERENT payload -> 409 Conflict
		var mismatchPayload = new TransferRequest
		{
			ReceiverWalletNumber = "WAL002",
			Amount = 50_000m,
			Description = "Tampered amount"
		};
		var conflict = await _client.SendAsync(AuthorizedRequest(HttpMethod.Post, "/api/v1/transfers", token, mismatchPayload, idemKey));
		Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
	}
}
