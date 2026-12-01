using System;
using KodaEWallet.Api.Middlewares;
using KodaEWallet.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace KodaEWallet.Api.Extensions;

public static class ResultExtensions
{
    public static ActionResult<T> ToActionResult<T>(this Result<T> result, ControllerBase controller)
	{
		if (result.IsSuccess)
		{
			return controller.Ok(result.Value);
		}

		return controller.ToProblemResult(result.Error);
	}

    public static ObjectResult ToProblemResult(this ControllerBase controller, Error error)
	{
		int status = error.Type switch
		{
			ErrorType.Validation => StatusCodes.Status400BadRequest,
			ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
			ErrorType.Forbidden => StatusCodes.Status403Forbidden,
			ErrorType.NotFound => StatusCodes.Status404NotFound,
			ErrorType.Conflict => StatusCodes.Status409Conflict,
			ErrorType.Unprocessable => StatusCodes.Status422UnprocessableEntity,
			_ => StatusCodes.Status500InternalServerError
		};

		var problem = new ProblemDetails
		{
			Status = status,
			Title = error.Message,
			Instance = controller.HttpContext.Request.Path
		};
		problem.Extensions["code"] = error.Code;
		if (controller.HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out object? cid) && cid is string correlationId)
		{
			problem.Extensions["correlationId"] = correlationId;
		}

		return new ObjectResult(problem) { StatusCode = status };
	}
}
