using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Antiforgery;

namespace Celd.Server.Infrastructure;

public sealed class ErrorHandling(RequestDelegate next, ILogger<ErrorHandling> logger)
{
	public async Task InvokeAsync(HttpContext context)
	{
		try
		{
			await next(context);
		}
		catch (AppException exception)
		{
			context.Response.StatusCode = exception.StatusCode;
			await context.Response.WriteAsJsonAsync(new { error = exception.Message });
		}
		catch (BadHttpRequestException)
		{
			context.Response.StatusCode = StatusCodes.Status400BadRequest;
			await context.Response.WriteAsJsonAsync(new { error = "The request body was invalid." });
		}
		catch (AntiforgeryValidationException)
		{
			context.Response.StatusCode = StatusCodes.Status400BadRequest;
			await context.Response.WriteAsJsonAsync(new { error = "A valid CSRF token is required." });
		}
		catch (DbUpdateConcurrencyException)
		{
			context.Response.StatusCode = StatusCodes.Status409Conflict;
			await context.Response.WriteAsJsonAsync(new { error = "The record changed. Refresh and try again." });
		}
		catch (DbUpdateException)
		{
			context.Response.StatusCode = StatusCodes.Status409Conflict;
			await context.Response.WriteAsJsonAsync(new { error = "The requested change conflicts with current data." });
		}
		catch (Exception exception)
		{
			logger.LogError(exception, "An unexpected request error occurred.");
			context.Response.StatusCode = StatusCodes.Status500InternalServerError;
			await context.Response.WriteAsJsonAsync(new { error = "An unexpected server error occurred." });
		}
	}
}