using Damechat.Core.Avatars;

namespace Damechat.Server.Http;

/// <summary>
/// Addresses are null without an avatar. The version makes a new image a new address, which lets browsers keep
/// each forever.
/// </summary>
public static class AvatarHttp
{
    public static string? CharacterUrl(int id, DateTime? updatedAt) => Url($"characters/{id}/avatar", updatedAt);

    public static string? CharacterThumbnailUrl(int id, DateTime? updatedAt) => Url($"characters/{id}/thumbnail", updatedAt);

    public static string? PersonaThumbnailUrl(int id, DateTime? updatedAt) => Url($"personas/{id}/thumbnail", updatedAt);

    public static async Task<IResult> SendAsync(this HttpContext context, Task<CharacterAvatar?> loading)
        => await loading is { } avatar ? Send(context, avatar.Data, avatar.ContentType) : NotFound;

    public static async Task<IResult> SendThumbnailAsync(this HttpContext context, Task<byte[]?> loading)
        => await loading is { } thumbnail ? Send(context, thumbnail, Thumbnail.ContentType) : NotFound;

    public static async Task<byte[]> ReadFileAsync(this Stream body, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await body.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    private static IResult NotFound => Results.Problem("Avatar not found.", statusCode: StatusCodes.Status404NotFound);

    private static IResult Send(HttpContext context, byte[] image, string contentType)
    {
        context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return Results.Bytes(image, contentType);
    }

    private static string? Url(string path, DateTime? updatedAt)
        => updatedAt is { } version ? $"/api/{path}?v={version.Ticks}" : null;
}
