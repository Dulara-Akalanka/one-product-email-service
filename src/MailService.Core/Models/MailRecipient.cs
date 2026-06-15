namespace MailService.Core.Models;

/// <summary>An email recipient (To / Cc / Bcc).</summary>
public sealed class MailRecipient
{
    /// <summary>SMTP address, e.g. "user@example.com".</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>Optional display name.</summary>
    public string? Name { get; set; }
}
