namespace Damechat.Core.Chats;

/// <summary>
/// Stands in for everything from the root up to and including its message.
/// Being tied to a message, it applies to exactly the branches that contain that message.
/// </summary>
public sealed class Summary
{
    public int Id { get; init; }
    public int MessageId { get; init; }
    public Message? Message { get; init; }
    public required string Content { get; set; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
}
