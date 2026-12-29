namespace Damechat.Server.Http;

public static class CacheHeaders
{
    /// <summary>Only for addresses that change along with what is behind them.</summary>
    public static void CacheForever(this HttpResponse response) => response.Headers.CacheControl = "private, max-age=31536000, immutable";
}
