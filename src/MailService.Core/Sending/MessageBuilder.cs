using MailService.Core.Models;
using Microsoft.Graph.Models;

namespace MailService.Core.Sending;

/// <summary>Pure mapping from a <see cref="SendMailRequest"/> to a Graph <see cref="Message"/>.</summary>
public static class MessageBuilder
{
    public static Message Build(SendMailRequest request)
    {
        var message = new Message
        {
            Subject = request.Subject,
            Body = new ItemBody
            {
                ContentType = request.IsHtml ? BodyType.Html : BodyType.Text,
                Content = request.Body,
            },
            ToRecipients = ToRecipients(request.To),
            CcRecipients = ToRecipients(request.Cc),
            BccRecipients = ToRecipients(request.Bcc),
        };

        if (request.Attachments.Count > 0)
        {
            message.Attachments = request.Attachments
                .Select(a => (Attachment)new FileAttachment
                {
                    OdataType = "#microsoft.graph.fileAttachment",
                    Name = a.FileName,
                    ContentType = string.IsNullOrWhiteSpace(a.ContentType)
                        ? "application/octet-stream"
                        : a.ContentType,
                    ContentBytes = Convert.FromBase64String(a.ContentBase64),
                })
                .ToList();
        }

        return message;
    }

    private static List<Recipient> ToRecipients(IEnumerable<MailRecipient> recipients) =>
        recipients
            .Where(r => !string.IsNullOrWhiteSpace(r.Address))
            .Select(r => new Recipient { EmailAddress = new EmailAddress { Address = r.Address, Name = r.Name } })
            .ToList();
}
