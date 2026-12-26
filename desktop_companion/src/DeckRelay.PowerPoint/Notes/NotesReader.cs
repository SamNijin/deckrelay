using System.Text;
using DeckRelay.PowerPoint.Com;

namespace DeckRelay.PowerPoint.Notes;

/// <summary>Reads the notes body placeholder, never the slide image, header, footer or master.</summary>
internal static class NotesReader
{
    private const int True = -1;
    private const int BodyPlaceholder = 2;

    public static string Read(ComScope scope, dynamic slide)
    {
        // Opening NotesPage on a slide without one would create it and mark the deck as changed.
        if ((int)slide.HasNotesPage != True)
        {
            return "";
        }

        var page = scope.Use(slide.NotesPage);
        var shapes = scope.Use(page.Shapes);
        var placeholders = scope.Use(shapes.Placeholders);
        var bodies = new List<string>();
        for (var index = 1; index <= (int)placeholders.Count; index++)
        {
            var shape = scope.Use(placeholders[index]);
            var format = scope.Use(shape.PlaceholderFormat);
            if ((int)format.Type == BodyPlaceholder && (int)shape.HasTextFrame == True)
            {
                var frame = scope.Use(shape.TextFrame);
                var range = scope.Use(frame.TextRange);
                bodies.Add((string)range.Text);
            }
        }

        return Normalize(string.Join('\r', bodies));
    }

    /// <summary>PowerPoint separates paragraphs with CR and soft breaks with VT; clients get LF.</summary>
    internal static string Normalize(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var character in text.ReplaceLineEndings("\n"))
        {
            if (character == '\v')
            {
                result.Append('\n');
            }
            else if (character is '\n' or '\t' || !char.IsControl(character))
            {
                result.Append(character);
            }
        }

        return result.ToString().TrimEnd();
    }
}
