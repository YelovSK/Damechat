namespace Damechat.Core.Chats;

public static class MessagePreview
{
    /// <summary>How much of a message is enough to fill a line.</summary>
    public const int Length = 200;

    /// <summary>Puts a message on one line, without its emphasis.</summary>
    public static string From(string content)
        => string.Join(' ', content.Replace("*", "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
