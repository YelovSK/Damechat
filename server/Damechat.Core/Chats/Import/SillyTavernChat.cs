using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Damechat.Core.Json;

namespace Damechat.Core.Chats.Import;

public sealed record ImportedText(string Content, DateTime CreatedAt, GenerationInfo? Generation);

/// <param name="Alternates">All versions of the message, the picked one included.</param>
public sealed record ImportedMessage(MessageRole Role, IReadOnlyList<ImportedText> Alternates, int Picked);

/// <summary>
/// One of SillyTavern's chat files: a line of JSON about the chat, then one for each message.
/// A branch is a file of its own that repeats everything before the split.
/// </summary>
/// <param name="BranchName">Null for the original chat.</param>
/// <param name="IsDated">Whether any message has a date. If not, <see cref="StartedAt"/> says nothing.</param>
public sealed partial record SillyTavernChat(string? BranchName, string? UserName, IReadOnlyList<ImportedMessage> Messages, bool IsDated)
{
    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd'@'HH'h'mm'm'ss's'fff'ms'",
        "yyyy-M-d '@'H'h' m'm' s's' FFF'ms'",
    ];

    /// <summary>The same for all branches of a chat, and different between chats.</summary>
    public DateTime StartedAt => PickedAt(0);

    public DateTime EndedAt => PickedAt(^1);

    /// <summary>Null if the file is something else. A chat without messages is still a chat.</summary>
    public static SillyTavernChat? Read(string fileName, ReadOnlySpan<byte> file)
    {
        if (ReadLines(file) is not [var header, .. var rest] || header.Object("chat_metadata") is not { } metadata)
            return null;

        var messages = new List<ImportedMessage>();
        var firstDate = rest.Select(line => Date(line)).FirstOrDefault(date => date is not null);
        var date = firstDate ?? DateTime.UnixEpoch;
        foreach (var line in rest)
        {
            date = Date(line) ?? date;
            messages.Add(ReadMessage(line, date));
        }

        var userName = rest.FirstOrDefault(line => line.Flag("is_user")).Text("name");
        var branchName = metadata.Text("main_chat").Length > 0 ? ShortName(fileName) : null;
        return new SillyTavernChat(branchName, userName.Length > 0 ? userName : null, messages, firstDate is not null);
    }

    private DateTime PickedAt(Index index)
    {
        var message = Messages[index];
        return message.Alternates[message.Picked].CreatedAt;
    }

    private static List<JsonElement> ReadLines(ReadOnlySpan<byte> file)
    {
        if (file.StartsWith(Encoding.UTF8.Preamble))
            file = file[Encoding.UTF8.Preamble.Length..];

        var lines = new List<JsonElement>();
        try
        {
            foreach (var range in file.Split((byte)'\n'))
            {
                var line = file[range].Trim(" \r\t"u8);
                if (!line.IsEmpty)
                    lines.Add(JsonElement.Parse(line));
            }
        }
        catch (JsonException)
        {
            return [];
        }

        return lines;
    }

    private static ImportedMessage ReadMessage(JsonElement line, DateTime date)
    {
        // The line itself describes the picked swipe. Its copy among the swipes can be outdated.
        var picked = ReadText(line.Text("mes"), line, date);
        if (line.Flag("is_user"))
            return new ImportedMessage(MessageRole.User, [picked], 0);

        var details = line.Items("swipe_info").ToList();
        var alternates = line.Texts("swipes")
            .Select((text, i) => i < details.Count ? ReadText(text, details[i], date) : new ImportedText(text, date, null))
            .ToList();

        var index = line.Number("swipe_id") ?? 0;
        if (index >= 0 && index < alternates.Count)
        {
            alternates[index] = picked;
        }
        else
        {
            index = alternates.Count;
            alternates.Add(picked);
        }

        return new ImportedMessage(MessageRole.Assistant, alternates, index);
    }

    private static ImportedText ReadText(string content, JsonElement details, DateTime fallbackDate)
        => new(content, Date(details) ?? fallbackDate, ReadGeneration(details));

    private static GenerationInfo? ReadGeneration(JsonElement details)
    {
        if (details.Object("extra") is not { } extra || extra.Text("model") is not { Length: > 0 } model)
            return null;

        var reasoning = extra.Text("reasoning").Trim();
        var duration = Date(details, "gen_finished") - Date(details, "gen_started");
        return new GenerationInfo
        {
            ProfileName = model,
            Model = model,
            Reasoning = reasoning.Length > 0 ? reasoning : null,
            FirstTokenMs = extra.Number("time_to_first_token"),
            TotalMs = (int?)duration?.TotalMilliseconds,
        };
    }

    /// <summary>The format has changed over the years, and files keep the one they were written with.</summary>
    private static DateTime? Date(JsonElement parent, string name = "send_date")
    {
        const long maxUnixMilliseconds = 253_402_300_799_999;
        if (parent.LongNumber(name) is { } milliseconds)
            return milliseconds is > 0 and <= maxUnixMilliseconds ? DateTimeOffset.FromUnixTimeMilliseconds(milliseconds).UtcDateTime : null;

        const DateTimeStyles styles = DateTimeStyles.AssumeLocal | DateTimeStyles.AdjustToUniversal;
        var text = parent.Text(name);
        return DateTime.TryParse(text, CultureInfo.InvariantCulture, styles, out var date)
            || DateTime.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, styles, out date)
                ? date
                : null;
    }

    /// <summary>"Mira - 2026-06-12@02h40m52s494ms - Branch #1" is just "Branch #1".</summary>
    private static string ShortName(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        return BranchSuffix().Match(name) is { Success: true } suffix ? suffix.Value : name;
    }

    [GeneratedRegex(@"(Branch|Checkpoint) #\d+$")]
    private static partial Regex BranchSuffix();
}
