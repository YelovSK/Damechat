using System.Buffers.Binary;
using System.Text;

namespace Damechat.Tests;

public static class TestImages
{
    /// <summary>One pixel.</summary>
    public static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP43+AAAARBAcAM0e2RAAAAAElFTkSuQmCC");

    public static byte[] PngWithText(string key, string text)
    {
        const int headerEnd = 33;
        return [.. Png[..headerEnd], .. PngChunk("tEXt", Encoding.ASCII.GetBytes($"{key}\0{text}")), .. Png[headerEnd..]];
    }

    /// <summary>The checksum is left empty.</summary>
    private static byte[] PngChunk(string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        return [.. length, .. Encoding.ASCII.GetBytes(type), .. data, 0, 0, 0, 0];
    }
}
