using Damechat.Core.Results;

namespace Damechat.Core.Avatars;

/// <summary>Kept apart from its owner, so that loading a character or persona never loads the image.</summary>
public abstract class Avatar
{
    public string ContentType { get; private set; } = "";
    public DateTime UpdatedAt { get; private set; }
    public byte[]? Thumbnail { get; private set; }

    /// <summary>
    /// Has to stay the last column: to reach a column, SQLite reads through everything stored before it.
    /// </summary>
    public byte[] Data { get; private set; } = [];

    public Result Replace(byte[] image)
    {
        if (ImageFormat.Detect(image) is not { } contentType)
            return Error.Invalid("The avatar has to be a PNG, JPEG or WebP image.");

        if (Avatars.Thumbnail.Create(image, contentType) is not { } thumbnail)
            return Error.Invalid("This image is damaged.");

        ContentType = contentType;
        Data = image;
        Thumbnail = thumbnail;
        UpdatedAt = DateTime.UtcNow;
        return new Ok();
    }

    public void RecreateThumbnail() => Thumbnail = Avatars.Thumbnail.Create(Data, ContentType);
}

public sealed class CharacterAvatar : Avatar
{
    public int CharacterId { get; init; }
}

public sealed class PersonaAvatar : Avatar
{
    public int PersonaId { get; init; }
}
