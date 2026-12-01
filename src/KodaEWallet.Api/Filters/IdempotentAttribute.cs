using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KodaEWallet.Api.Extensions;
using KodaEWallet.Api.Middlewares;
using KodaEWallet.Application.Abstractions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace KodaEWallet.Api.Filters;

[AttributeUsage(AttributeTargets.Method)]
public sealed class IdempotentAttribute(
    bool required = false,
    int ttlHours = 24
) : Attribute, IAsyncActionFilter
{
    public const string HeaderName = "Idempotency-Key";
	public const string ReplayedHeaderName = "X-Idempotent-Replayed";
	private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        HttpContext httpContext = context.HttpContext;
		string? rawKey = httpContext.Request.Headers[HeaderName].FirstOrDefault();

		if (string.IsNullOrWhiteSpace(rawKey))
		{
			if (required)
			{
				httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
				await httpContext.Response.WriteAsJsonAsync(CreateProblem(
					httpContext,
					StatusCodes.Status400BadRequest,
					"Header Idempotency-Key wajib disertakan untuk endpoint ini",
					"IDEMPOTENCY_KEY_REQUIRED"), httpContext.RequestAborted);
				return;
			}

			await next();
			return;
		}

		string key = rawKey.Trim();
		if (key.Length > 100)
		{
			httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
			await httpContext.Response.WriteAsJsonAsync(CreateProblem(
				httpContext,
				StatusCodes.Status400BadRequest,
				"Panjang Idempotency-Key maksimal 100 karakter",
				"IDEMPOTENCY_KEY_INVALID"), httpContext.RequestAborted);
			return;
		}

		long userId = httpContext.User.GetUserId();
		string endpoint = $"{httpContext.Request.Method}:{httpContext.Request.Path.Value?.ToLowerInvariant()}";
		string requestHash = ComputeRequestHash(context.ActionArguments);

		var store = httpContext.RequestServices.GetRequiredService<IIdempotencyStore>();
		var logger = httpContext.RequestServices.GetRequiredService<ILogger<IdempotentAttribute>>();
		CancellationToken ct = httpContext.RequestAborted;

		IdempotencyEntry? existing = await store.GetAsync(userId, endpoint, key, ct);
		if (existing is not null)
		{
			if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
			{
				logger.LogWarning(
					"Idempotency-Key conflict: UserId={UserId}, Endpoint={Endpoint}, Key={IdempotencyKey}",
					userId, endpoint, key);

				httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
				await httpContext.Response.WriteAsJsonAsync(CreateProblem(
					httpContext,
					StatusCodes.Status409Conflict,
					"Idempotency-Key sudah digunakan dengan payload berbeda",
					"IDEMPOTENCY_PAYLOAD_MISMATCH"), ct);
				return;
			}

			logger.LogInformation(
				"Idempotency replay: UserId={UserId}, Endpoint={Endpoint}, Key={IdempotencyKey}",
				userId, endpoint, key);

			httpContext.Response.Headers[ReplayedHeaderName] = "true";
			context.Result = new ContentResult
			{
				StatusCode = existing.ResponseStatusCode,
				ContentType = "application/json; charset=utf-8",
				Content = existing.ResponseBody
			};
			return;
		}

		ActionExecutedContext executed = await next();

		if (executed.Exception is null && executed.Result is ObjectResult objectResult)
		{
			int statusCode = objectResult.StatusCode ?? StatusCodes.Status200OK;
			if (statusCode is >= 200 and < 300)
			{
				string responseBody = JsonSerializer.Serialize(objectResult.Value, JsonOptions);
				await store.SaveAsync(
					new IdempotencyEntry(userId, endpoint, key, requestHash, statusCode, responseBody),
					TimeSpan.FromHours(Math.Max(1, ttlHours)),
					ct);
			}
		}
    }

    private static string ComputeRequestHash(IDictionary<string, object?> actionArguments)
	{
		var payloadArgs = actionArguments
			.Where(kv => kv.Value is not CancellationToken)
			.OrderBy(kv => kv.Key, StringComparer.Ordinal)
			.ToDictionary(kv => kv.Key, kv => kv.Value);

		string serialized = JsonSerializer.Serialize(payloadArgs, JsonOptions);
		byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(serialized));
		return Convert.ToHexString(hash);
	}

	private static ProblemDetails CreateProblem(HttpContext httpContext, int status, string title, string code)
	{
		var problem = new ProblemDetails
		{
			Status = status,
			Title = title,
			Instance = httpContext.Request.Path
		};
		problem.Extensions["code"] = code;
		if (httpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out object? cid) && cid is string correlationId)
		{
			problem.Extensions["correlationId"] = correlationId;
		}
		return problem;
	}
}
