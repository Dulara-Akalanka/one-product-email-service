using MailService.Core.Abstractions;
using MailService.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Graph.Users.Item.SendMail;

namespace MailService.Core.Sending;

public sealed class GraphMailSender : IMailSender
{
    private readonly ISenderCredentialStore _credentials;
    private readonly IGraphClientFactory _clientFactory;
    private readonly ILogger<GraphMailSender> _logger;

    public GraphMailSender(
        ISenderCredentialStore credentials,
        IGraphClientFactory clientFactory,
        ILogger<GraphMailSender> logger)
    {
        _credentials = credentials;
        _clientFactory = clientFactory;
        _logger = logger;
    }

    public async Task<SendMailResult> SendAsync(SendMailRequest request, string systemId, CancellationToken ct = default)
    {
        try
        {
            var creds = await _credentials.GetAsync(systemId, ct);
            var client = _clientFactory.GetClient(creds);
            var message = MessageBuilder.Build(request);

            await client.Users[creds.Mailbox].SendMail.PostAsync(
                new SendMailPostRequestBody
                {
                    Message = message,
                    SaveToSentItems = request.SaveToSentItems,
                },
                cancellationToken: ct);

            _logger.LogInformation(
                "Mail sent for system {SystemId} from {Mailbox} to {Count} recipient(s).",
                systemId, creds.Mailbox, request.To.Count);

            return SendMailResult.Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send mail for system {SystemId}.", systemId);
            return SendMailResult.Fail(ex.Message);
        }
    }
}
