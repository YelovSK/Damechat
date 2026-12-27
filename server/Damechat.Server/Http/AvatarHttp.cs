using Damechat.Core.Avatars;

namespace Damechat.Server.Http;

public static class AvatarHttp
{
    /// <summary>
    /// Where a character's avatar is served, or null without one. The version makes a new image a new address,
    /// which lets browsers keep each forever.
    /// </summary>
    public static string? CharacterUrl(int id, DateTime? updatedAt) => Url("characters", id, updatedAt);

    /// <inheritdoc cref="CharacterUrl"/>
    public static string? PersonaUrl(int id, DateTime? updatedAt) => Url("personas", id, updatedAt);

    public static async Task<IResult> SendAsync(this HttpContext context, Task<Avatar?> loading)
    {
        if (await loading is not { } avatar)
            return Results.Problem("Avatar not found.", statusCode: StatusCodes.Status404NotFound);

        context.Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return Results.Bytes(avatar.Data, avatar.ContentType);
    }

    public static async Task<byte[]> ReadFileAsync(this Stream body, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await body.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    private static string? Url(string owners, int id, DateTime? updatedAt)
        => updatedAt is { } version ? $"/api/{owners}/{id}/avatar?v={version.Ticks}" : null;
}
