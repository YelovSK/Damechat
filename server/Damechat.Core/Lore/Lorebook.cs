using Damechat.Core.Characters;

namespace Damechat.Core.Lore;

public sealed class Lorebook
{
    public int Id { get; init; }
    public required string Name { get; set; }
    public List<LoreEntry> Entries { get; set; } = [];
    public List<Character> Characters { get; set; } = [];
}
