using System.Text.RegularExpressions;

namespace Damechat.Server.Http;

public static partial class ClientFiles
{
    /// <summary>Serves the client, which publishing has already compressed.</summary>
    public static void MapClient(this WebApplication app)
    {
        app.MapStaticAssets().Add(endpoint =>
        {
            if (endpoint is not RouteEndpointBuilder { RoutePattern.RawText: { } path, RequestDelegate: { } send } || !HashedName.IsMatch(path))
                return;

            endpoint.RequestDelegate = context =>
            {
                // Sending the file sets a header of its own, which makes browsers ask for changes every time.
                context.Response.OnStarting(() =>
                {
                    context.Response.CacheForever();
                    return Task.CompletedTask;
                });
                return send(context);
            };
        });
        // It names all the others, so an old one would keep the browser on an old version.
        app.MapFallbackToFile("index.html", new StaticFileOptions { OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache" });
    }

    /// <summary>What the Angular build calls files whose name changes with their content, such as chunk-Dqc_0XXe.js.</summary>
    [GeneratedRegex(@"-[\w-]{8}\.(js|css|woff2)$")]
    private static partial Regex HashedName { get; }
}
