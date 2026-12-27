using System.Buffers.Binary;
using System.Text;

namespace Damechat.Core.Characters;

/// <summary>Reads the text chunks of a PNG, which is where character cards hide their data.</summary>
internal static class PngText
{
    private const int ChunkHeaderLength = 8;
    private const int ChecksumLength = 4;

    // Fixed by the PNG standard.
    private static ReadOnlySpan<byte> Signature => [137, 80, 78, 71, 13, 10, 26, 10];

    public static bool IsPng(ReadOnlySpan<byte> file) => file.StartsWith(Signature);

    /// <summary>The value of the text chunk with this keyword, or an empty span.</summary>
    public static ReadOnlySpan<byte> Find(ReadOnlySpan<byte> png, string keyword)
    {
        Span<byte> prefix = stackalloc byte[keyword.Length + 1];
        Encoding.ASCII.GetBytes(keyword, prefix);
        prefix[^1] = 0;

        var rest = png[Math.Min(Signature.Length, png.Length)..];
        while (rest.Length >= ChunkHeaderLength)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(rest);
            if (length > rest.Length - ChunkHeaderLength)
                break;

            var data = rest.Slice(ChunkHeaderLength, (int)length);
            if (rest[4..8].SequenceEqual("tEXt"u8) && data.StartsWith(prefix))
                return data[prefix.Length..];

            rest = rest[Math.Min(ChunkHeaderLength + data.Length + ChecksumLength, rest.Length)..];
        }

        return [];
    }
}
