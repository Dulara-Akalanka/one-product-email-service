using System.Security.Claims;

namespace MailService.Core.Abstractions;

/// <summary>Validates a Keycloak-issued bearer token. Used by the Functions worker host.</summary>
public interface ITokenValidator
{
    Task<TokenValidationOutcome> ValidateAsync(string token, CancellationToken ct = default);
}

public sealed class TokenValidationOutcome
{
    public bool Succeeded { get; init; }
    public ClaimsPrincipal? Principal { get; init; }

    /// <summary>The calling system identity (azp / client_id).</summary>
    public string? SystemId { get; init; }

    public IReadOnlyCollection<string> Scopes { get; init; } = Array.Empty<string>();
    public string? Error { get; init; }

    public bool HasScope(string scope) => Scopes.Contains(scope, StringComparer.Ordinal);

    public static TokenValidationOutcome Fail(string error) => new() { Succeeded = false, Error = error };
}
