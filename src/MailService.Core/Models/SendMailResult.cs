namespace MailService.Core.Models;

/// <summary>Outcome of a send operation.</summary>
public sealed class SendMailResult
{
    public bool Success { get; init; }

    public string? Error { get; init; }

    public static SendMailResult Ok() => new() { Success = true };

    public static SendMailResult Fail(string error) => new() { Success = false, Error = error };
}
