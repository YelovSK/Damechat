namespace Damechat.Core.Avatars;

public static class ImageFormat
{
    /// <summary>
    /// The format judged by the file's first bytes, or null if it isn't supported. Works as a file extension, and as
    /// a content type after "image/".
    /// </summary>
    public static string? Detect(ReadOnlySpan<byte> file) => file switch
    {
        [0x89, (byte)'P', (byte)'N', (byte)'G', ..] => "png",
        [0xFF, 0xD8, 0xFF, ..] => "jpeg",
        [(byte)'R', (byte)'I', (byte)'F', (byte)'F', _, _, _, _, (byte)'W', (byte)'E', (byte)'B', (byte)'P', ..] => "webp",
        _ => null,
    };
}
