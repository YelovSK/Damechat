using System.Buffers.Binary;
using System.Text;
using Damechat.Core.Characters;

namespace Damechat.Tests.Characters;

public class CharacterCardTests
{
    private const string V2 =
        """
        {
          "spec": "chara_card_v2",
          "data": {
            "name": "Mira",
            "description": "A smuggler.",
            "first_mes": "Hello.",
            "alternate_greetings": ["Hey.", ""],
            "character_book": {
              "entries": [{ "keys": ["anchor"], "content": "A bar.", "comment": "Bar", "insertion_order": 5 }]
            }
          }
        }
        """;

    [Fact]
    public void ReadsJson()
    {
        var character = Read(Encoding.UTF8.GetBytes(V2));

        Assert.Equal("Mira", character.Name);
        Assert.Equal(["Hello.", "Hey."], character.Greetings);
        Assert.Null(character.Avatar);

        var entry = Assert.Single(Assert.Single(character.Lorebooks).Entries);
        Assert.Equal(("Bar", "A bar.", 5, true), (entry.Title, entry.Content, entry.SortOrder, entry.IsEnabled));
    }

    [Fact]
    public void ReadsV1Json() => Assert.Equal("Mira", Read("""{ "name": "Mira" }"""u8).Name);

    [Fact]
    public void ReadsPngAndKeepsItAsTheAvatar()
    {
        const int headerEnd = 33;
        var text = Chunk("tEXt", Encoding.ASCII.GetBytes("chara\0" + Convert.ToBase64String(Encoding.UTF8.GetBytes(V2))));
        byte[] png = [.. TestImages.Png[..headerEnd], .. text, .. TestImages.Png[headerEnd..]];

        var character = Read(png);

        Assert.Equal("Mira", character.Name);
        Assert.Equal(png, character.Avatar!.Data);
    }

    [Fact]
    public void RejectsAnythingElse()
    {
        Assert.False(CharacterCard.Read("nope"u8).IsSuccess(out _, out _));
        Assert.False(CharacterCard.Read("[]"u8).IsSuccess(out _, out _));
        Assert.False(CharacterCard.Read(Png()).IsSuccess(out _, out _));
        Assert.False(CharacterCard.Read(Png([0xFF, 0xFF, 0xFF, 0xFF, 1, 2, 3, 4])).IsSuccess(out _, out _));
    }

    private static Character Read(ReadOnlySpan<byte> file)
    {
        Assert.True(CharacterCard.Read(file).IsSuccess(out var character, out _));
        return character;
    }

    private static byte[] Png(params byte[][] chunks)
        => [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A, .. chunks.SelectMany(chunk => chunk)];

    private static byte[] Chunk(string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        return [.. length, .. Encoding.ASCII.GetBytes(type), .. data, 0, 0, 0, 0];
    }
}
