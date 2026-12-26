using System.Globalization;

namespace DeckRelay.PowerPoint.Session;

/// <summary>Maps PowerPoint's stable numeric SlideID to the opaque protocol ID.</summary>
internal static class SlideIds
{
    private const string Prefix = "slide-";

    public static string Format(int slideId) => Prefix + slideId.ToString(CultureInfo.InvariantCulture);

    public static bool TryParse(string value, out int slideId)
    {
        slideId = 0;
        return value.StartsWith(Prefix, StringComparison.Ordinal)
            && int.TryParse(value.AsSpan(Prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out slideId);
    }
}
