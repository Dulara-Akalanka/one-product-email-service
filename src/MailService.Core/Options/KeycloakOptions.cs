namespace MailService.Core.Options;

/// <summary>Keycloak (OIDC) resource-server validation settings.</summary>
public sealed class KeycloakOptions
{
    public const string SectionName = "Keycloak";

    /// <summary>Realm authority, e.g. "https://keycloak.example.com/realms/mailservice".</summary>
    public string Authority { get; set; } = string.Empty;

    /// <summary>Expected audience claim, e.g. "mailservice-api".</summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>Scope a caller must present to send mail.</summary>
    public string RequiredScope { get; set; } = "mail.send";

    /// <summary>Require HTTPS for OIDC metadata. Disable only for local dev.</summary>
    public bool RequireHttpsMetadata { get; set; } = true;
}
