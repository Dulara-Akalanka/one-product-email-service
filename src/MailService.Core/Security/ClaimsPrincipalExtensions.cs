using System.Security.Claims;

namespace MailService.Core.Security;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The calling system's identity (Keycloak azp / client_id).</summary>
    public static string? GetSystemId(this ClaimsPrincipal user) =>
        user.FindFirst("azp")?.Value ?? user.FindFirst("client_id")?.Value;

    /// <summary>True if the (space-delimited) "scope" claim contains the given scope.</summary>
    public static bool HasScope(this ClaimsPrincipal user, string scope)
    {
        var scopeClaim = user.FindFirst("scope")?.Value;
        return !string.IsNullOrWhiteSpace(scopeClaim)
            && scopeClaim.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(scope, StringComparer.Ordinal);
    }
}
