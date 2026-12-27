namespace Damechat.Core.Characters;

/// <summary>Kept apart from <see cref="Character"/> so loading a character never loads its image.</summary>
public sealed class CharacterAvatar
{
    public int CharacterId { get; init; }
    public required string ContentType { get; set; }
    public required byte[] Data { get; set; }
}
