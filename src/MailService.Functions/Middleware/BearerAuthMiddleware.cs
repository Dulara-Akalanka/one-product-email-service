using MailService.Core.Abstractions;
using MailService.Core.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Options;

namespace MailService.Functions.Middleware;

/// <summary>
/// Validates the Keycloak bearer token for HTTP-triggered functions using the shared
/// <see cref="ITokenValidator"/> from Core. Mirrors the API host's JWT bearer policy.
/// </summary>
public sealed class BearerAuthMiddleware : IFunctionsWorkerMiddleware
{
    public const string SystemIdItemKey = "SystemId";

    private readonly ITokenValidator _validator;
    private readonly KeycloakOptions _keycloak;

    public BearerAuthMiddleware(ITokenValidator validator, IOptions<KeycloakOptions> keycloak)
    {
        _validator = validator;
        _keycloak = keycloak.Value;
    }

    public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
    {
        var httpContext = context.GetHttpContext();
        if (httpContext is null)
        {
            await next(context); // non-HTTP trigger; nothing to authenticate
            return;
        }

        var path = httpContext.Request.Path.Value ?? string.Empty;
        if (path.EndsWith("/health", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        if (!TryGetBearer(httpContext, out var token))
        {
            await WriteAsync(httpContext, StatusCodes.Status401Unauthorized, "Missing bearer token.");
            return;
        }

        var outcome = await _validator.ValidateAsync(token, httpContext.RequestAborted);
        if (!outcome.Succeeded)
        {
            await WriteAsync(httpContext, StatusCodes.Status401Unauthorized, outcome.Error ?? "Invalid token.");
            return;
        }

        if (!outcome.HasScope(_keycloak.RequiredScope))
        {
            await WriteAsync(httpContext, StatusCodes.Status403Forbidden, "Insufficient scope.");
            return;
        }

        httpContext.User = outcome.Principal!;
        context.Items[SystemIdItemKey] = outcome.SystemId ?? string.Empty;

        await next(context);
    }

    private static bool TryGetBearer(HttpContext ctx, out string token)
    {
        token = string.Empty;
        var header = ctx.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return false;

        token = header["Bearer ".Length..].Trim();
        return token.Length > 0;
    }

    private static async Task WriteAsync(HttpContext ctx, int status, string message)
    {
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsJsonAsync(new { success = false, error = message });
    }
}
