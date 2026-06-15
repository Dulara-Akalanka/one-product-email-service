using System.Security.Claims;
using MailService.Core.Abstractions;
using MailService.Core.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace MailService.Core.Security;

/// <summary>
/// Validates Keycloak access tokens against the realm's OIDC metadata (JWKS cached/refreshed
/// by <see cref="ConfigurationManager{T}"/>). Used by the Functions worker middleware; the
/// ASP.NET Core API host uses native JWT bearer with the same <see cref="KeycloakOptions"/>.
/// </summary>
public sealed class KeycloakTokenValidator : ITokenValidator
{
    private readonly KeycloakOptions _options;
    private readonly ConfigurationManager<OpenIdConnectConfiguration> _configManager;
    private readonly JsonWebTokenHandler _handler = new();

    public KeycloakTokenValidator(IOptions<KeycloakOptions> options)
    {
        _options = options.Value;
        var metadataAddress = $"{_options.Authority.TrimEnd('/')}/.well-known/openid-configuration";
        _configManager = new ConfigurationManager<OpenIdConnectConfiguration>(
            metadataAddress,
            new OpenIdConnectConfigurationRetriever(),
            new HttpDocumentRetriever { RequireHttps = _options.RequireHttpsMetadata });
    }

    public async Task<TokenValidationOutcome> ValidateAsync(string token, CancellationToken ct = default)
    {
        try
        {
            var config = await _configManager.GetConfigurationAsync(ct);

            var parameters = new TokenValidationParameters
            {
                ValidIssuer = config.Issuer,
                ValidateIssuer = true,
                ValidAudience = _options.Audience,
                ValidateAudience = true,
                IssuerSigningKeys = config.SigningKeys,
                ValidateIssuerSigningKey = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(2),
            };

            var result = await _handler.ValidateTokenAsync(token, parameters);
            if (!result.IsValid)
                return TokenValidationOutcome.Fail(result.Exception?.Message ?? "Invalid token.");

            var principal = new ClaimsPrincipal(result.ClaimsIdentity);

            return new TokenValidationOutcome
            {
                Succeeded = true,
                Principal = principal,
                SystemId = GetClaim(result.Claims, "azp") ?? GetClaim(result.Claims, "client_id"),
                Scopes = ExtractScopes(result.Claims),
            };
        }
        catch (Exception ex)
        {
            return TokenValidationOutcome.Fail(ex.Message);
        }
    }

    private static string? GetClaim(IDictionary<string, object> claims, string type) =>
        claims.TryGetValue(type, out var value) ? value?.ToString() : null;

    private static IReadOnlyCollection<string> ExtractScopes(IDictionary<string, object> claims)
    {
        // Keycloak emits scopes in the space-delimited "scope" claim.
        if (claims.TryGetValue("scope", out var value) && value is string scope && !string.IsNullOrWhiteSpace(scope))
            return scope.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Array.Empty<string>();
    }
}
