namespace MailService.Core.Options;

/// <summary>Azure Key Vault settings for per-system Graph secrets.</summary>
public sealed class KeyVaultOptions
{
    public const string SectionName = "KeyVault";

    /// <summary>Vault URI, e.g. "https://kv-mailservice.vault.azure.net/".</summary>
    public string VaultUri { get; set; } = string.Empty;

    /// <summary>How long resolved per-system credentials are cached.</summary>
    public int SecretCacheMinutes { get; set; } = 30;
}
