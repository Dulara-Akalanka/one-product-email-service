using Azure.Security.KeyVault.Secrets;
using MailService.Core.Abstractions;
using MailService.Core.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace MailService.Core.Security;

/// <summary>
/// Resolves a calling system's Graph credentials + mailbox from Key Vault, using the
/// per-system secret prefix from <see cref="MailSystemsOptions"/>. Results are cached.
/// </summary>
public sealed class KeyVaultSenderCredentialStore : ISenderCredentialStore
{
    private readonly SecretClient _secrets;
    private readonly IMemoryCache _cache;
    private readonly MailSystemsOptions _systems;
    private readonly KeyVaultOptions _vault;

    public KeyVaultSenderCredentialStore(
        SecretClient secrets,
        IMemoryCache cache,
        IOptions<MailSystemsOptions> systems,
        IOptions<KeyVaultOptions> vault)
    {
        _secrets = secrets;
        _cache = cache;
        _systems = systems.Value;
        _vault = vault.Value;
    }

    public async Task<SenderCredentials> GetAsync(string systemId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(systemId) || !_systems.Systems.TryGetValue(systemId, out var cfg))
            throw new UnauthorizedAccessException($"System '{systemId}' is not authorized to send mail.");

        var creds = await _cache.GetOrCreateAsync($"creds:{systemId}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_vault.SecretCacheMinutes);
            var p = cfg.SecretPrefix;
            return new SenderCredentials(
                TenantId: await GetSecretAsync($"{p}-tenantid", ct),
                ClientId: await GetSecretAsync($"{p}-graph-clientid", ct),
                ClientSecret: await GetSecretAsync($"{p}-graph-secret", ct),
                Mailbox: await GetSecretAsync($"{p}-mailbox", ct));
        });

        return creds ?? throw new InvalidOperationException($"Could not resolve credentials for system '{systemId}'.");
    }

    private async Task<string> GetSecretAsync(string name, CancellationToken ct)
    {
        var response = await _secrets.GetSecretAsync(name, cancellationToken: ct);
        return response.Value.Value;
    }
}
