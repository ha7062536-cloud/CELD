using Microsoft.AspNetCore.Antiforgery;

namespace Celd.Server.Infrastructure;

public sealed class CsrfProtection(RequestDelegate next, IAntiforgery antiforgery)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var isApiMutation =
            context.Request.Path.StartsWithSegments("/api")
            && !HttpMethods.IsGet(context.Request.Method)
            && !HttpMethods.IsHead(context.Request.Method)
            && !HttpMethods.IsOptions(context.Request.Method);

        if (isApiMutation)
        {
            await antiforgery.ValidateRequestAsync(context);
        }

        await next(context);
    }
}
