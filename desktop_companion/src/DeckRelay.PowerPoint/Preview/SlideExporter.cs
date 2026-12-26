using DeckRelay.Core.Adapters;
using DeckRelay.PowerPoint.Com;

namespace DeckRelay.PowerPoint.Preview;

/// <summary>Exports one slide as PNG. PowerPoint can only write files, so each export is a short-lived one.</summary>
internal sealed class SlideExporter : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("deckrelay-").FullName;

    public PreviewImage Export(ComScope scope, dynamic presentation, dynamic slide, int maxLongEdge)
    {
        var setup = scope.Use(presentation.PageSetup);
        var (width, height) = Fit((float)setup.SlideWidth, (float)setup.SlideHeight, maxLongEdge);
        var path = Path.Combine(_directory, $"{Guid.NewGuid():N}.png");
        try
        {
            slide.Export(path, "PNG", width, height);
            return new PreviewImage(File.ReadAllBytes(path), "image/png");
        }
        catch (IOException exception)
        {
            throw new AdapterException(AdapterFailure.Failed, "The slide image could not be read.", exception);
        }
        finally
        {
            File.Delete(path);
        }
    }

    internal static (int Width, int Height) Fit(float width, float height, int maxLongEdge)
    {
        var scale = maxLongEdge / Math.Max(width, height);
        return (Math.Max(1, (int)Math.Round(width * scale)), Math.Max(1, (int)Math.Round(height * scale)));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // Each file was already deleted after use; only an empty directory can remain.
        }
    }
}
