namespace MailService.Core.Models;

/// <summary>A file attachment carried inline in the send request (base64).</summary>
public sealed class MailAttachment
{
    /// <summary>File name as it should appear in the email.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>MIME type, e.g. "application/pdf". Defaults to application/octet-stream.</summary>
    public string? ContentType { get; set; }

    /// <summary>Base64-encoded file content.</summary>
    public string ContentBase64 { get; set; } = string.Empty;
}
