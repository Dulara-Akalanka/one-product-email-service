using MailService.Core.Abstractions;
using MailService.Core.DependencyInjection;
using MailService.Core.Models;
using MailService.Core.Options;
using MailService.Core.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// All business logic (sending, Key Vault credential store, Graph clients).
builder.Services.AddMailServiceCore(builder.Configuration);

var keycloak = builder.Configuration.GetSection(KeycloakOptions.SectionName).Get<KeycloakOptions>()
               ?? new KeycloakOptions();

// Resource server: validate Keycloak-issued bearer tokens. No token issuance here.
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = keycloak.Authority;
        options.Audience = keycloak.Audience;
        options.RequireHttpsMetadata = keycloak.RequireHttpsMetadata;
        options.MapInboundClaims = false; // keep "scope"/"azp" claim names verbatim
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthPolicies.CanSendMail, policy =>
        policy.RequireAuthenticatedUser()
              .RequireAssertion(ctx => ctx.User.HasScope(keycloak.RequiredScope)));
});

builder.Services.AddOpenApi();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference(options => options.WithTitle("MailService API"));

// TLS is terminated by the host/edge in every target deployment
// (Azure App Service "HTTPS Only", IIS bindings, or a reverse proxy/gateway),
// so no in-process HTTPS redirect — it only warns on HTTP and risks proxy loops.
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
   .AllowAnonymous();

app.MapPost("/api/mail/send", async (
        SendMailRequest request,
        IMailSender sender,
        HttpContext http,
        CancellationToken ct) =>
{
    if (request.To.Count == 0 || string.IsNullOrWhiteSpace(request.Subject))
        return Results.BadRequest(new { success = false, error = "At least one 'To' recipient and a subject are required." });

    var systemId = http.User.GetSystemId();
    if (string.IsNullOrWhiteSpace(systemId))
        return Results.Problem("Token is missing the client identity (azp) claim.", statusCode: StatusCodes.Status403Forbidden);

    var result = await sender.SendAsync(request, systemId, ct);
    return result.Success
        ? Results.Ok(new { success = true })
        : Results.Problem(result.Error, statusCode: StatusCodes.Status502BadGateway);
})
.RequireAuthorization(AuthPolicies.CanSendMail);

app.Run();
