using Microsoft.Graph;

namespace MailService.Core.Abstractions;

/// <summary>Builds (and caches) a <see cref="GraphServiceClient"/> per set of system credentials.</summary>
public interface IGraphClientFactory
{
    GraphServiceClient GetClient(SenderCredentials credentials);
}
