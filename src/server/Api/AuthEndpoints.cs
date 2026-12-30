

using System.Security.Claims;
using Celd.Server.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace Celd.Server.Api;

public static class AuthEndpoints
{
    private const int MaxFailedAttempts = 5;

    private static readonly TimeSpan LockoutDuration =
        TimeSpan.FromMinutes(15);

    public static void MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/auth/me", (HttpContext context) => Results.Ok(new
        {
            id = context.User.FindFirstValue(ClaimTypes.NameIdentifier),
            name = context.User.Identity?.Name,
            role = context.User.FindFirstValue(ClaimTypes.Role)
        })).RequireAuthorization();

        endpoints.MapPost("/api/auth/sign-in", async (
            SignInRequest request,
            HttpContext context,
            CeldDbContext database) =>
        {
            var email = request.Email?.Trim().ToLowerInvariant() ?? "";
            var password = request.Password ?? "";
            var now = DateTime.UtcNow;

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrEmpty(password))
            {
                return Results.Json(
                    new { error = "Email or password is incorrect." },
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            var account = await database.UserAccounts
                .SingleOrDefaultAsync(user => user.Email == email);

            var attempt = await database.LoginAttempts
                .SingleOrDefaultAsync(item => item.Email == email);

            // Check whether the account is currently locked.
            if (attempt?.LockedUntilUtc is DateTime lockedUntil &&
                lockedUntil > now)
            {
                var remainingSeconds = (int)Math.Ceiling(
                    (lockedUntil - now).TotalSeconds);

                return Results.Json(
                    new
                    {
                        error = "Too many failed attempts. Try again later.",
                        locked = true,
                        remainingSeconds
                    },
                    statusCode: StatusCodes.Status429TooManyRequests);
            }

            // Reset the counter when the lockout period expires.
            if (attempt is not null &&
                attempt.LockedUntilUtc is DateTime expiredUntil &&
                expiredUntil <= now)
            {
                attempt.FailedAttempts = 0;
                attempt.LockedUntilUtc = null;
            }

            // Verify credentials.
            if (account is null || !account.VerifyPassword(password))
            {
                if (attempt is null)
                {
                    attempt = new LoginAttempt
                    {
                        Email = email,
                        FailedAttempts = 0,
                        UpdatedAtUtc = now
                    };

                    database.LoginAttempts.Add(attempt);
                }

                attempt.FailedAttempts++;
                attempt.UpdatedAtUtc = now;

                if (attempt.FailedAttempts >= MaxFailedAttempts)
                {
                    attempt.LockedUntilUtc = now.Add(LockoutDuration);
                }

                await database.SaveChangesAsync();

                if (attempt.LockedUntilUtc is DateTime newLockout &&
                    newLockout > now)
                {
                    return Results.Json(
                        new
                        {
                            error = "Too many failed attempts. Try again later.",
                            locked = true,
                            remainingSeconds = (int)Math.Ceiling(
                                (newLockout - now).TotalSeconds)
                        },
                        statusCode: StatusCodes.Status429TooManyRequests);
                }

                return Results.Json(
                    new { error = "Email or password is incorrect." },
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            // Successful login: reset failed attempts.
            if (attempt is not null)
            {
                attempt.FailedAttempts = 0;
                attempt.LockedUntilUtc = null;
                attempt.UpdatedAtUtc = now;

                await database.SaveChangesAsync();
            }

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.DisplayName),
                new Claim(ClaimTypes.Role, account.Role)
            };

            var identity = new ClaimsIdentity(
                claims,
                CookieAuthenticationDefaults.AuthenticationScheme);

            await context.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            return Results.Ok(new
            {
                id = account.Id,
                name = account.DisplayName,
                role = account.Role
            });
        });

        endpoints.MapPost("/api/auth/sign-out", async (HttpContext context) =>
        {
            await context.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);

            return Results.NoContent();
        }).RequireAuthorization();
    }

    private sealed record SignInRequest(string Email, string Password);
}
