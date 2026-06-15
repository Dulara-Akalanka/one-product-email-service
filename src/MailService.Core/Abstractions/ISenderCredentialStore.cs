namespace MailService.Core.Abstractions;

/// <summary>Resolves the Graph sending credentials and mailbox for a calling system.</summary>
public interface ISenderCredentialStore
{
    /// <param name="systemId">The calling system's identity (Keycloak client_id / azp).</param>
    Task<SenderCredentials> GetAsync(string systemId, CancellationToken ct = default);
}

/// <summary>Per-system Graph app registration credentials and the mailbox to send from.</summary>
public sealed record SenderCredentials(string TenantId, string ClientId, string ClientSecret, string Mailbox);
