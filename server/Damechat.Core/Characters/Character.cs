using Damechat.Core.Avatars;
using Damechat.Core.Lore;

namespace Damechat.Core.Characters;

public sealed class Character
{
    public int Id { get; init; }
    public required string Name { get; set; }
    public string Description { get; set; } = "";
    public string Personality { get; set; } = "";
    public string Scenario { get; set; } = "";
    public string ExampleDialogue { get; set; } = "";

    /// <summary>Replaces the preset's instructions unless empty. May embed them with {{original}}.</summary>
    public string Instructions { get; set; } = "";

    /// <summary>Replaces the preset's post-history instructions unless empty. May embed them with {{original}}.</summary>
    public string PostHistoryInstructions { get; set; } = "";

    /// <summary>Opening messages. A new chat starts with all of them as alternates of each other.</summary>
    public List<string> Greetings { get; set; } = [];

    public string CreatorNotes { get; set; } = "";

    /// <summary>
    /// The name of the SillyTavern card file it was imported from, without extension. Tells characters apart that
    /// have the same name. Null if it came from elsewhere.
    /// </summary>
    public string? SillyTavernFile { get; set; }

    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public CharacterAvatar? Avatar { get; set; }
    public List<Lorebook> Lorebooks { get; set; } = [];
}
