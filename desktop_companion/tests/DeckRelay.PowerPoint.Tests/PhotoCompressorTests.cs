using System.Drawing;
using System.Drawing.Imaging;
using DeckRelay.Core.Adapters;
using DeckRelay.Desktop.Preview;

namespace DeckRelay.PowerPoint.Tests;

/// <summary>Compiled and run on Windows only.</summary>
public class PhotoCompressorTests
{
    [Fact]
    public void TC_F_005_05_A_photo_becomes_a_smaller_jpeg_of_the_same_size_in_pixels()
    {
        // A soft gradient with a little noise, like a photo.
        var random = new Random(1);
        var photo = Png((x, y) =>
        {
            int Channel(int value) => Math.Clamp(value + random.Next(-6, 7), 0, 255);
            return Color.FromArgb(Channel(x / 3), Channel(y / 2), Channel((x + y) / 5));
        });

        var result = PhotoCompressor.Compact(photo);

        Assert.Equal("image/jpeg", result.ContentType);
        Assert.True(result.Content.Length < photo.Content.Length * 0.6);
        using var stream = new MemoryStream(result.Content);
        using var image = Image.FromStream(stream);
        Assert.Equal((640, 360), (image.Width, image.Height));
    }

    [Fact]
    public void TC_F_005_05_Small_and_unreadable_images_stay_as_they_are()
    {
        var plain = Png((_, _) => Color.White);
        var broken = new PreviewImage(new byte[300_000], "image/png");

        Assert.Same(plain, PhotoCompressor.Compact(plain));
        Assert.Same(broken, PhotoCompressor.Compact(broken));
    }

    private static PreviewImage Png(Func<int, int, Color> color)
    {
        using var bitmap = new Bitmap(640, 360);
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                bitmap.SetPixel(x, y, color(x, y));
            }
        }

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return new PreviewImage(stream.ToArray(), "image/png");
    }
}
