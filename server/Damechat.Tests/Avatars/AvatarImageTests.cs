using Damechat.Core.Avatars;
using PhotoSauce.MagicScaler;

namespace Damechat.Tests.Avatars;

public class AvatarImageTests
{
    [Theory]
    [InlineData("png")]
    [InlineData("jpeg")]
    [InlineData("webp")]
    public void DetectsSupportedFormats(string format) => Assert.Equal(format, AvatarImage.DetectFormat(Encode("image/" + format)));

    [Fact]
    public void RejectsEverythingElse()
    {
        Assert.Null(AvatarImage.DetectFormat([]));
        Assert.Null(AvatarImage.DetectFormat("""{ "name": "Mira" }"""u8.ToArray()));
        Assert.Null(AvatarImage.DetectFormat(Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7")));
    }

    private static byte[] Encode(string contentType)
    {
        // Reading the format first makes sure that the codecs are set up.
        Assert.Equal("png", AvatarImage.DetectFormat(TestImages.Png));

        var settings = new ProcessImageSettings();
        Assert.True(settings.TrySetEncoderFormat(contentType));
        using var output = new MemoryStream();
        MagicImageProcessor.ProcessImage(TestImages.Png, output, settings);
        return output.ToArray();
    }
}
