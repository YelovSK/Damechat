using PhotoSauce.MagicScaler;
using PhotoSauce.NativeCodecs.Libjpeg;
using PhotoSauce.NativeCodecs.Libpng;
using PhotoSauce.NativeCodecs.Libwebp;

namespace Damechat.Core.Avatars;

public static class Thumbnail
{
    public const string ContentType = "image/webp";

    // Three times the size of the largest avatar in a list, for sharp images on dense screens.
    private const int MaxWidth = 240;
    private const int MaxHeight = 360;

    static Thumbnail() => CodecManager.Configure(codecs =>
    {
        codecs.UseLibjpeg();
        codecs.UseLibpng();
        codecs.UseLibwebp();
    });

    /// <summary>A small WebP version of the image, or null if the image can't be read.</summary>
    public static byte[]? Create(byte[] image, string contentType)
    {
        var firstFrame = 0..1;
        var settings = new ProcessImageSettings
        {
            Width = MaxWidth,
            Height = MaxHeight,
            ResizeMode = CropScaleMode.Max,
            DecoderOptions = contentType switch
            {
                "image/png" => new PngDecoderOptions(firstFrame),
                "image/webp" => new WebpDecoderOptions(firstFrame, true, true),
                _ => null,
            },
        };
        settings.TrySetEncoderFormat(ContentType);

        using var output = new MemoryStream();
        try
        {
            MagicImageProcessor.ProcessImage(image, output, settings);
        }
        catch (Exception)
        {
            // Every codec throws its own kind of exception for damaged files.
            return null;
        }

        return output.ToArray();
    }
}
