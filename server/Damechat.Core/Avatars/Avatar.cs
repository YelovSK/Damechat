namespace Damechat.Core.Avatars;

/// <summary>Kept apart from its owner, so that loading a character or persona doesn't load the thumbnail.</summary>
public abstract class Avatar
{
    /// <summary>The original image. A new image always gets a new name.</summary>
    public string FileName { get; set; } = "";
    public byte[] Thumbnail { get; set; } = [];
}

public sealed class CharacterAvatar : Avatar
{
    public int CharacterId { get; init; }
}

public sealed class PersonaAvatar : Avatar
{
    public int PersonaId { get; init; }
}
