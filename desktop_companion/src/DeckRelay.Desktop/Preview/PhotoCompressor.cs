using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using DeckRelay.Core.Adapters;

namespace DeckRelay.Desktop.Preview;

/// <summary>
/// Turns large slide images into JPEG when that makes them much smaller, as with photos. Text and
/// drawings stay PNG, which is both sharper and smaller for them.
/// </summary>
internal static class PhotoCompressor
{
    private const int SmallEnough = 150 * 1024;
    private const double WorthwhileShare = 0.6;
    private const long Quality = 85;

    private static readonly ImageCodecInfo? Encoder =
        ImageCodecInfo.GetImageEncoders().FirstOrDefault(codec => codec.FormatID == ImageFormat.Jpeg.Guid);

    public static PreviewImage Compact(PreviewImage image)
    {
        if (image.ContentType != "image/png" || image.Content.Length <= SmallEnough || Encoder is null)
        {
            return image;
        }

        try
        {
            using var source = new MemoryStream(image.Content);
            using var bitmap = Image.FromStream(source);
            using var parameters = new EncoderParameters(1);
            parameters.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, Quality);
            using var result = new MemoryStream();
            bitmap.Save(result, Encoder, parameters);
            return result.Length < image.Content.Length * WorthwhileShare
                ? new PreviewImage(result.ToArray(), "image/jpeg")
                : image;
        }
        catch (Exception exception) when (exception is ExternalException or ArgumentException)
        {
            // The original image is still correct, only larger.
            return image;
        }
    }
}
