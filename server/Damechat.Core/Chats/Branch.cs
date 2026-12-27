namespace Damechat.Core.Chats;

/// <summary>
/// A named pointer to a message. The branch's history is the path from the root to that message,
/// so branches share messages, and where two of them split follows from the tree.
/// </summary>
public sealed class Branch
{
    public int Id { get; init; }
    public int ChatId { get; init; }
    public Chat? Chat { get; init; }

    /// <summary>Null until the user names the branch or sends the first message in it.</summary>
    public string? Name { get; set; }

    /// <summary>Null while the branch has no messages.</summary>
    public int? HeadMessageId { get; set; }
    public Message? HeadMessage { get; set; }

    /// <summary>The branch this one was split off, or null for the original one.</summary>
    public int? ParentBranchId { get; set; }
    public Branch? ParentBranch { get; set; }

    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
