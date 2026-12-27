using Damechat.Core.Avatars;
using Damechat.Core.Results;

namespace Damechat.Server.Data;

/// <summary>
/// The original images. Files are written before the database is saved and deleted after, so a crash in between can
/// leave a file that nothing uses, but never an avatar without its file.
/// </summary>
public sealed class AvatarFiles(string folder)
{
    /// <summary>Gives the avatar a new image. The file of its old one is left for the caller to delete.</summary>
    public Result Replace(Avatar avatar, byte[] image)
    {
        if (AvatarImage.DetectFormat(image) is not { } format)
            return Error.Invalid("The avatar has to be a PNG, JPEG or WebP image.");

        if (AvatarImage.CreateThumbnail(image, format) is not { } thumbnail)
            return Error.Invalid("This image is damaged.");

        avatar.FileName = Write(image, format);
        avatar.Thumbnail = thumbnail;
        return new Ok();
    }

    /// <summary>The image of a character card, or null if the card has none that can be read.</summary>
    public CharacterAvatar? FromCard(byte[] card)
    {
        var avatar = new CharacterAvatar();
        return Replace(avatar, card) is Ok ? avatar : null;
    }

    public string Write(byte[] image, string? format)
    {
        var name = $"{Guid.CreateVersion7():N}.{format}";
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(PathOf(name), image);
        return name;
    }

    public string PathOf(string fileName) => Path.Combine(folder, fileName);

    public void Delete(string? fileName)
    {
        if (fileName is not null)
            File.Delete(PathOf(fileName));
    }
}
