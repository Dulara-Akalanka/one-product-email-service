using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using MailService.Core.Abstractions;
using MailService.Core.Options;
using MailService.Core.Security;
using MailService.Core.Sending;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MailService.Core.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers all MailService business services. Both hosts call this.</summary>
    public static IServiceCollection AddMailServiceCore(this IServiceCollection services, IConfiguration config)
    {
        services.AddMemoryCache();

        services.AddOptions<KeycloakOptions>().Bind(config.GetSection(KeycloakOptions.SectionName));
        services.AddOptions<KeyVaultOptions>().Bind(config.GetSection(KeyVaultOptions.SectionName));
        services.AddOptions<MailSystemsOptions>().Bind(config.GetSection(MailSystemsOptions.SectionName));

        // SecretClient authenticates to Key Vault via DefaultAzureCredential:
        // Managed Identity in Azure, a service-principal cert on IIS / on-prem.
        services.AddSingleton(_ =>
        {
            var vaultUri = config.GetSection(KeyVaultOptions.SectionName)["VaultUri"];
            if (string.IsNullOrWhiteSpace(vaultUri))
                throw new InvalidOperationException("KeyVault:VaultUri is not configured.");
            return new SecretClient(new Uri(vaultUri), new DefaultAzureCredential());
        });

        services.AddSingleton<IGraphClientFactory, CachingGraphClientFactory>();
        services.AddScoped<ISenderCredentialStore, KeyVaultSenderCredentialStore>();
        services.AddScoped<IMailSender, GraphMailSender>();
        services.AddSingleton<ITokenValidator, KeycloakTokenValidator>();

        return services;
    }
}
