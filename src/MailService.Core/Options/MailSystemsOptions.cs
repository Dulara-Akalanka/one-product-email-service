namespace MailService.Core.Options;

/// <summary>
/// Allowlist mapping a Keycloak client (the calling system's <c>azp</c>/<c>client_id</c>)
/// to its Key Vault secret set.
/// </summary>
public sealed class MailSystemsOptions
{
    public const string SectionName = "MailSystems";

    /// <summary>Key = Keycloak client_id. Value = that system's config.</summary>
    public Dictionary<string, MailSystemConfig> Systems { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
}

public sealed class MailSystemConfig
{
    /// <summary>Key Vault secret name prefix, e.g. "mailsvc-corebrain".</summary>
    public string SecretPrefix { get; set; } = string.Empty;
}
