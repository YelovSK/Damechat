using Damechat.Core.Avatars;

namespace Damechat.Core.Personas;

/// <summary>Who the user plays as.</summary>
public sealed class Persona
{
    public int Id { get; init; }
    public required string Name { get; set; }
    public string Description { get; set; } = "";
    public PersonaAvatar? Avatar { get; set; }
}
