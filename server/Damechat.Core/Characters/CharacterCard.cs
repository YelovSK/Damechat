using System.Buffers.Text;
using System.Text.Json;
using Damechat.Core.Avatars;
using Damechat.Core.Json;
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
            // The character is worth having even if its image is damaged.
            var avatar = new CharacterAvatar();
            if (avatar.Replace(file.ToArray()) is Ok)
                character.Avatar = avatar;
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

        var name = card.Text("name").Trim();
        if (name.Length == 0)
            return null;

        return new Character
        {
            Name = name,
            Description = card.Text("description"),
            Personality = card.Text("personality"),
            Scenario = card.Text("scenario"),
            ExampleDialogue = card.Text("mes_example"),
            Instructions = card.Text("system_prompt"),
            PostHistoryInstructions = card.Text("post_history_instructions"),
            CreatorNotes = card.Text("creator_notes"),
            Greetings = [.. card.Texts("alternate_greetings").Prepend(card.Text("first_mes")).Where(g => !string.IsNullOrWhiteSpace(g))],
            Lorebooks = ReadLorebook(card, name) is { } lorebook ? [lorebook] : [],
        };
    }

    private static Lorebook? ReadLorebook(JsonElement card, string characterName)
    {
        if (!card.TryGetProperty("character_book", out var book) || book.ValueKind != JsonValueKind.Object)
            return null;

        var entries = book.Items("entries")
            .Where(entry => entry.ValueKind == JsonValueKind.Object)
            .Select(entry => new LoreEntry
            {
                Title = entry.Text("name") is { Length: > 0 } title ? title : entry.Text("comment"),
                Content = entry.Text("content"),
                Keys = [.. entry.Texts("keys")],
                IsConstant = entry.Flag("constant", fallback: false),
                IsEnabled = entry.Flag("enabled", fallback: true),
                SortOrder = entry.Number("insertion_order") ?? 0,
            })
            .ToList();

        if (entries.Count == 0)
            return null;

        var name = book.Text("name");
        return new Lorebook { Name = name.Length > 0 ? name : $"{characterName}'s lore", Entries = entries };
    }
}
