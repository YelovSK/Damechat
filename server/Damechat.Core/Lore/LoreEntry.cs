namespace Damechat.Core.Lore;

public sealed class LoreEntry
{
    public int Id { get; init; }
    public int LorebookId { get; init; }
    public string Title { get; set; } = "";
    public required string Content { get; set; }

    /// <summary>The entry is added to the prompt when a recent message mentions any of these.</summary>
    public List<string> Keys { get; set; } = [];

    /// <summary>Always in the prompt, whatever the messages mention.</summary>
    public bool IsConstant { get; set; }

    public bool IsEnabled { get; set; } = true;
    public int SortOrder { get; set; }
}
