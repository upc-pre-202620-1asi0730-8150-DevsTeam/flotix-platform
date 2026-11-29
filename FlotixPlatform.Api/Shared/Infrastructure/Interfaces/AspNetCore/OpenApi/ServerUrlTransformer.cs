using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace FlotixPlatform.Api.Shared.Infrastructure.Interfaces.AspNetCore.OpenApi;

/// <summary>
///     Sets the server URL shown in Scalar from the "OpenApi:ServerUrl" setting. Behind Railway's proxy the app
///     sees plain http, so without this Scalar would call http://... and the browser would fail to fetch.
///     When the setting is empty (local development) the default behavior is kept.
/// </summary>
public sealed class ServerUrlTransformer(IConfiguration configuration) : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        var serverUrl = configuration["OpenApi:ServerUrl"];
        if (string.IsNullOrWhiteSpace(serverUrl)) return Task.CompletedTask;

        document.Servers = [new OpenApiServer { Url = serverUrl.TrimEnd('/') }];
        return Task.CompletedTask;
    }
}
