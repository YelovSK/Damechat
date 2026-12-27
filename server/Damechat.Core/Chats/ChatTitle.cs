namespace Damechat.Core.Chats;

public static class ChatTitle
{
    private const int MaxLength = 60;

    /// <summary>Names a chat or branch after the message that started it.</summary>
    public static string FromMessage(string content)
    {
        var line = content.AsSpan().Trim();
        var lineEnd = line.IndexOfAny('\r', '\n');
        if (lineEnd >= 0)
            line = line[..lineEnd];

        var text = line.ToString().Replace("*", "").Trim();
        if (text.Length <= MaxLength)
            return text;

        var wordEnd = text.LastIndexOf(' ', MaxLength);
        return text[..(wordEnd > 0 ? wordEnd : MaxLength)] + "…";
    }
}
