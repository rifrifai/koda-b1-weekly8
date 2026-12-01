using System;
using KodaEWallet.Application.Abstractions;

namespace KodaEWallet.Api.Middlewares;

public sealed class CorrelationIdMiddleware(
    RequestDelegate next,
    ILogger<CorrelationIdMiddleware> logger
)
{
    public const string HeaderName = "X-Correlation-ID";
	public const string ItemKey = "CorrelationId";

	public async Task InvokeAsync(HttpContext context, ICorrelationContext correlationContext)
	{
		string incoming = context.Request.Headers[HeaderName].FirstOrDefault() ?? string.Empty;
		string correlationId = SanitizeOrGenerate(incoming);

		correlationContext.CorrelationId = correlationId;
		context.Items[ItemKey] = correlationId;
		context.TraceIdentifier = correlationId;
		context.Response.Headers[HeaderName] = correlationId;

		using (logger.BeginScope(new Dictionary<string, object>
		{
			["CorrelationId"] = correlationId,
			["RequestPath"] = context.Request.Path.Value ?? string.Empty,
			["RequestMethod"] = context.Request.Method
		}))
		{
			await next(context);
		}
	}

	private static string SanitizeOrGenerate(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
			return Guid.NewGuid().ToString("N");

		string trimmed = raw.Trim();
		return trimmed.Length <= 64 ? trimmed : trimmed[..64];
	}
}
