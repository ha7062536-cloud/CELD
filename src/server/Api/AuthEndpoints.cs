using System.Security.Claims;
using Celd.Server.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;

namespace Celd.Server.Api;

public static class AuthEndpoints
{
	public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
	{
		endpoints.MapGet("/api/auth/csrf", (HttpContext context, IAntiforgery antiforgery) =>
		{
			var tokens = antiforgery.GetAndStoreTokens(context);
			return Results.Ok(new { token = tokens.RequestToken });
		});

		endpoints.MapGet("/api/auth/me", (HttpContext context) => Results.Ok(new
		{
			id = context.User.FindFirstValue(ClaimTypes.NameIdentifier),
			name = context.User.Identity?.Name,
			role = context.User.FindFirstValue(ClaimTypes.Role)
		})).RequireAuthorization();

		endpoints.MapPost("/api/auth/sign-in", async (SignInRequest request, HttpContext context, CeldDbContext database) =>
		{
			var email = request.Email.Trim().ToLowerInvariant();
			var account = await database.UserAccounts.AsNoTracking().SingleOrDefaultAsync(user => user.Email == email);
			if (account is null || !account.VerifyPassword(request.Password))
			{
				return Results.Unauthorized();
			}

			var claims = new[]
					{
								new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
								new Claim(ClaimTypes.Name, account.DisplayName),
								new Claim(ClaimTypes.Role, account.Role)
				};
			var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
			await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
			return Results.Ok(new { id = account.Id, name = account.DisplayName, role = account.Role });
		});

		endpoints.MapPost("/api/auth/sign-out", async (HttpContext context) =>
		{
			await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
			return Results.NoContent();
		}).RequireAuthorization();
	}

	private sealed record SignInRequest(string Email, string Password);
}