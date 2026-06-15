using MailService.Core.Models;

namespace MailService.Core.Abstractions;

/// <summary>Sends an email on behalf of a calling system.</summary>
public interface IMailSender
{
    /// <param name="request">The message to send.</param>
    /// <param name="systemId">The calling system's identity (Keycloak client_id / azp).</param>
    Task<SendMailResult> SendAsync(SendMailRequest request, string systemId, CancellationToken ct = default);
}
