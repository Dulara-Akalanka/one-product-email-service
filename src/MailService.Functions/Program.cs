using MailService.Core.DependencyInjection;
using MailService.Functions.Middleware;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

// Structured config (Keycloak / KeyVault / MailSystems) from appsettings.json + env vars.
builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

builder.ConfigureFunctionsWebApplication();

builder.Services.AddMailServiceCore(builder.Configuration);

// Validate the Keycloak bearer token before any HTTP function runs.
builder.UseMiddleware<BearerAuthMiddleware>();

builder.Build().Run();
