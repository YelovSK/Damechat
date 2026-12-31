using System.ComponentModel.DataAnnotations.Schema;

namespace Damechat.Core.Lore;

public sealed class Lorebook
{
    public int Id { get; init; }
    public required string Name { get; set; }

    [NotMapped]
    public List<LoreEntry> Entries { get; init; } = [];
}
