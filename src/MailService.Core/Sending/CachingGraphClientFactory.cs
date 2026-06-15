using System.Collections.Concurrent;
using Azure.Identity;
using MailService.Core.Abstractions;
using Microsoft.Graph;

namespace MailService.Core.Sending;

/// <summary>
/// Caches one <see cref="GraphServiceClient"/> per credential set. Keyed including the
/// secret so a rotated secret transparently yields a fresh client.
/// </summary>
public sealed class CachingGraphClientFactory : IGraphClientFactory
{
    private static readonly string[] Scopes = { "https://graph.microsoft.com/.default" };
    private readonly ConcurrentDictionary<string, GraphServiceClient> _cache = new();

    public GraphServiceClient GetClient(SenderCredentials credentials)
    {
        var key = $"{credentials.TenantId}|{credentials.ClientId}|{credentials.ClientSecret.GetHashCode()}";
        return _cache.GetOrAdd(key, _ =>
        {
            var credential = new ClientSecretCredential(
                credentials.TenantId, credentials.ClientId, credentials.ClientSecret);
            return new GraphServiceClient(credential, Scopes);
        });
    }
}
