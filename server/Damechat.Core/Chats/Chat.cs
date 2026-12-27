using Damechat.Core.Characters;
using Damechat.Core.Personas;

namespace Damechat.Core.Chats;

/// <summary>One story: a tree of messages and the branches that run through it.</summary>
public sealed class Chat
{
    public int Id { get; init; }
    public int CharacterId { get; init; }
    public Character? Character { get; init; }
    public int? PersonaId { get; set; }
    public Persona? Persona { get; set; }

    /// <summary>Null until the user names the chat or sends the first message.</summary>
    public string? Title { get; set; }

    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<Branch> Branches { get; init; } = [];
    public List<Message> Messages { get; init; } = [];
}
