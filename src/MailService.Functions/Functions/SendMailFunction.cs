using MailService.Core.Abstractions;
using MailService.Core.Models;
using MailService.Functions.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Azure.Functions.Worker;

namespace MailService.Functions.Functions;

public sealed class SendMailFunction
{
    private readonly IMailSender _sender;

    public SendMailFunction(IMailSender sender) => _sender = sender;

    // Route prefix "api" is applied by the Functions host => POST /api/mail/send
    // (matches the API host). AuthorizationLevel.Anonymous: BearerAuthMiddleware gates it.
    [Function("SendMail")]
    public async Task<IResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "mail/send")] HttpRequest req,
        FunctionContext context,
        CancellationToken ct)
    {
        var request = await req.ReadFromJsonAsync<SendMailRequest>(ct);
        if (request is null)
            return Results.BadRequest(new { success = false, error = "Invalid request body." });

        if (request.To.Count == 0 || string.IsNullOrWhiteSpace(request.Subject))
            return Results.BadRequest(new { success = false, error = "At least one 'To' recipient and a subject are required." });

        var systemId = context.Items.TryGetValue(BearerAuthMiddleware.SystemIdItemKey, out var value)
            ? value as string
            : null;

        if (string.IsNullOrWhiteSpace(systemId))
            return Results.Json(new { success = false, error = "Missing client identity." }, statusCode: StatusCodes.Status403Forbidden);

        var result = await _sender.SendAsync(request, systemId, ct);
        return result.Success
            ? Results.Ok(new { success = true })
            : Results.Json(new { success = false, error = result.Error }, statusCode: StatusCodes.Status502BadGateway);
    }
}
