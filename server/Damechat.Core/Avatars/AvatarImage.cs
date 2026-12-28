using PhotoSauce.MagicScaler;
using PhotoSauce.NativeCodecs.Libjpeg;
using PhotoSauce.NativeCodecs.Libpng;
using PhotoSauce.NativeCodecs.Libwebp;

namespace Damechat.Core.Avatars;

public static class AvatarImage
{
    public const string ThumbnailContentType = "image/webp";

    // Three times the size of the largest avatar in a list, for sharp images on dense screens.
    private const int MaxWidth = 240;
    private const int MaxHeight = 360;

    static AvatarImage() => CodecManager.Configure(codecs =>
    {
        codecs.UseLibjpeg();
        codecs.UseLibpng();
        codecs.UseLibwebp();
    });

    /// <summary>What comes after "image/" in the content type, or null if the image can't be read or isn't supported.</summary>
    public static string? DetectFormat(byte[] image)
    {
        try
        {
            return ImageFileInfo.Load(image).MimeType switch
            {
                "image/png" => "png",
                "image/jpeg" => "jpeg",
                "image/webp" => "webp",
                _ => null,
            };
        }
        catch (Exception)
        {
            // Every codec throws its own kind of exception for damaged files.
            return null;
        }
    }

    /// <summary>The thumbnail cropped to exactly this size, or as it is if it would have to be larger than thumbnails get.</summary>
    public static byte[] FitThumbnail(byte[] thumbnail, int width, int height)
    {
        if (width is < 1 or > MaxWidth || height is < 1 or > MaxHeight)
            return thumbnail;

        var settings = new ProcessImageSettings
        {
            Width = width,
            Height = height,
            ResizeMode = CropScaleMode.Crop,
            Anchor = CropAnchor.Top,
            // The defaults draw dark outlines around bright shapes, which stand out at this size.
            Interpolation = InterpolationSettings.Hermite,
            Sharpen = false,
            // Above the default, as the thumbnail has already lost some quality.
            EncoderOptions = new WebpLossyEncoderOptions(90),
        };
        settings.TrySetEncoderFormat(ThumbnailContentType);

        using var output = new MemoryStream();
        MagicImageProcessor.ProcessImage(thumbnail, output, settings);
        return output.ToArray();
    }

    /// <summary>A small WebP version of the image, or null if the image can't be read.</summary>
    public static byte[]? CreateThumbnail(byte[] image, string? format)
    {
        var firstFrame = 0..1;
        var settings = new ProcessImageSettings
        {
            Width = MaxWidth,
            Height = MaxHeight,
            ResizeMode = CropScaleMode.Max,
            DecoderOptions = format switch
            {
                "png" => new PngDecoderOptions(firstFrame),
                "webp" => new WebpDecoderOptions(firstFrame, true, true),
                _ => null,
            },
        };
        settings.TrySetEncoderFormat(ThumbnailContentType);

        using var output = new MemoryStream();
        try
        {
            MagicImageProcessor.ProcessImage(image, output, settings);
        }
        catch (Exception)
        {
            return null;
        }

        return output.ToArray();
    }
}
