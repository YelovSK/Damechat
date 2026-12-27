using Damechat.Core.Avatars;
using Damechat.Server.Data;

namespace Damechat.Server.Http;

/// <summary>
/// Addresses are null without an avatar. The file name in them makes a new image a new address, which lets browsers
/// keep each forever.
/// </summary>
public static class AvatarHttp
{
    public static string? CharacterUrl(int id, string? fileName) => Url($"characters/{id}/avatar", fileName);

    public static string? CharacterThumbnailUrl(int id, string? fileName) => Url($"characters/{id}/thumbnail", fileName);

    public static string? PersonaThumbnailUrl(int id, string? fileName) => Url($"personas/{id}/thumbnail", fileName);

    public static async Task<IResult> SendAvatarAsync(this HttpContext context, AvatarFiles files, Task<string?> loadingFileName)
    {
        if (await loadingFileName is not { } fileName || files.PathOf(fileName) is var path && !File.Exists(path))
            return NotFound;

        context.CacheForever();
        return Results.File(path, $"image/{Path.GetExtension(fileName)[1..]}");
    }

    public static async Task<IResult> SendThumbnailAsync(this HttpContext context, int? width, int? height, Task<byte[]?> loading)
    {
        if (await loading is not { } thumbnail)
            return NotFound;

        if (width is not null && height is not null)
            thumbnail = AvatarImage.FitThumbnail(thumbnail, width.Value, height.Value);

        context.CacheForever();
        return Results.Bytes(thumbnail, AvatarImage.ThumbnailContentType);
    }

    public static async Task<byte[]> ReadFileAsync(this Stream body, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await body.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    private static IResult NotFound => Results.Problem("Avatar not found.", statusCode: StatusCodes.Status404NotFound);

    private static void CacheForever(this HttpContext context)
        => context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";

    private static string? Url(string path, string? fileName)
        => fileName is null ? null : $"/api/{path}?v={Path.GetFileNameWithoutExtension(fileName)}";
}
