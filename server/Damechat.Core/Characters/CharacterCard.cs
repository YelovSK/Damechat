using System.Buffers.Text;
using System.Text.Json;
using Damechat.Core.Avatars;
using Damechat.Core.Lore;
using Damechat.Core.Results;

namespace Damechat.Core.Characters;

/// <summary>Reads SillyTavern character cards: JSON (V1 to V3), either as is or embedded in a PNG.</summary>
public static class CharacterCard
{
    public static Result<Character> Read(ReadOnlySpan<byte> file)
    {
        var isImage = ImageFormat.Detect(file) is not null;
        var json = file;
        if (isImage)
        {
            var embedded = PngText.Find(file, "ccv3");
            if (embedded.IsEmpty)
                embedded = PngText.Find(file, "chara");

            if (embedded.IsEmpty)
                return Error.Invalid("This image has no character data in it.");

            var decoded = new byte[Base64.GetMaxDecodedFromUtf8Length(embedded.Length)];
            if (Base64.DecodeFromUtf8(embedded, decoded, out _, out var written) != System.Buffers.OperationStatus.Done)
                return Error.Invalid("The character data in this image is damaged.");

            json = decoded.AsSpan(0, written);
        }

        if (Parse(json) is not { } character)
            return Error.Invalid("This isn't a character card.");

        if (isImage)
        {
            character.Avatar = new CharacterAvatar();
            character.Avatar.Replace(file.ToArray());
        }

        return character;
    }

    private static Character? Parse(ReadOnlySpan<byte> json)
    {
        JsonElement card;
        try
        {
            card = JsonElement.Parse(json);
        }
        catch (JsonException)
        {
            return null;
        }

        if (card.ValueKind != JsonValueKind.Object)
            return null;

        // V1 has the fields at the top, later versions wrap them in "data".
        if (card.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object)
            card = data;

        var name = Text(card, "name").Trim();
        if (name.Length == 0)
            return null;

        return new Character
        {
            Name = name,
            Description = Text(card, "description"),
            Personality = Text(card, "personality"),
            Scenario = Text(card, "scenario"),
            ExampleDialogue = Text(card, "mes_example"),
            Instructions = Text(card, "system_prompt"),
            PostHistoryInstructions = Text(card, "post_history_instructions"),
            CreatorNotes = Text(card, "creator_notes"),
            Greetings = [.. Texts(card, "alternate_greetings").Prepend(Text(card, "first_mes")).Where(g => !string.IsNullOrWhiteSpace(g))],
            Lorebooks = ReadLorebook(card, name) is { } lorebook ? [lorebook] : [],
        };
    }

    private static Lorebook? ReadLorebook(JsonElement card, string characterName)
    {
        if (!card.TryGetProperty("character_book", out var book) || book.ValueKind != JsonValueKind.Object)
            return null;

        var entries = Items(book, "entries")
            .Where(entry => entry.ValueKind == JsonValueKind.Object)
            .Select(entry => new LoreEntry
            {
                Title = Text(entry, "name") is { Length: > 0 } title ? title : Text(entry, "comment"),
                Content = Text(entry, "content"),
                Keys = [.. Texts(entry, "keys")],
                IsConstant = Flag(entry, "constant", fallback: false),
                IsEnabled = Flag(entry, "enabled", fallback: true),
                SortOrder = Number(entry, "insertion_order"),
            })
            .ToList();

        if (entries.Count == 0)
            return null;

        var name = Text(book, "name");
        return new Lorebook { Name = name.Length > 0 ? name : $"{characterName}'s lore", Entries = entries };
    }

    // Cards come from all kinds of editors, so a field of the wrong type counts as missing.
    private static string Text(JsonElement parent, string name)
        => parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : "";

    private static bool Flag(JsonElement parent, string name, bool fallback)
        => parent.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : fallback;

    private static int Number(JsonElement parent, string name)
        => parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
            ? number
            : 0;

    private static IEnumerable<JsonElement> Items(JsonElement parent, string name)
        => parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array ? value.EnumerateArray() : [];

    private static IEnumerable<string> Texts(JsonElement parent, string name)
        => Items(parent, name).Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()!);
}
