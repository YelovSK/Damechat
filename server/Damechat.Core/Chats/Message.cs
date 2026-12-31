using System.ComponentModel.DataAnnotations.Schema;

namespace Damechat.Core.Chats;

public enum MessageRole
{
    User,
    Assistant,
}

public enum MessageStatus
{
    Complete,
    Generating,
    Stopped,
    Failed,
}

/// <summary>A node of the chat's message tree. Assistant messages with the same parent are alternates.</summary>
public sealed class Message
{
    public int Id { get; init; }
    public int ChatId { get; set; }
    public int? ParentId { get; set; }

    [NotMapped]
    public Message? Parent { get; init; }

    /// <summary>Counts from 1 at the start of the chat, so it is also the length of the path that ends here.</summary>
    public required int Position { get; init; }

    public required MessageRole Role { get; init; }
    public string Content { get; set; } = "";
    public MessageStatus Status { get; set; }

    /// <summary>Null for user messages and greetings.</summary>
    public GenerationInfo? Generation { get; set; }

    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}
