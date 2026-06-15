using System.ComponentModel.DataAnnotations;

namespace MailService.Core.Models;

/// <summary>Payload a calling system posts to send one email.</summary>
public sealed class SendMailRequest
{
    [Required]
    [MinLength(1, ErrorMessage = "At least one 'To' recipient is required.")]
    public List<MailRecipient> To { get; set; } = new();

    public List<MailRecipient> Cc { get; set; } = new();

    public List<MailRecipient> Bcc { get; set; } = new();

    [Required]
    public string Subject { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    /// <summary>True to send the body as HTML; false for plain text.</summary>
    public bool IsHtml { get; set; } = true;

    /// <summary>Whether Graph saves a copy in the sender mailbox's Sent Items.</summary>
    public bool SaveToSentItems { get; set; } = true;

    public List<MailAttachment> Attachments { get; set; } = new();
}
