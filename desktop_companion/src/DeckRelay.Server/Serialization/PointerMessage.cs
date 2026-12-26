using System.Text.Json;
using DeckRelay.Core.Pointer;

namespace DeckRelay.Server.Serialization;

/// <summary>A pointer move, or its end when <paramref name="Point"/> is null.</summary>
public sealed record PointerMessage(string SessionId, string SlideId, SlidePoint? Point)
{
    /// <summary>
    /// Recognizes messages of type pointer. Content that makes no sense becomes a point off the
    /// slide, which is refused, instead of ending the connection.
    /// </summary>
    public static bool TryParse(ReadOnlySpan<byte> message, out PointerMessage parsed)
    {
        parsed = new PointerMessage("", "", null);
        try
        {
            var wire = JsonSerializer.Deserialize<Wire>(message, Protocol.Json);
            if (wire?.Type != "pointer")
            {
                return false;
            }

            parsed = new PointerMessage(
                wire.SessionId ?? "",
                wire.SlideId ?? "",
                wire.Active == false ? null : new SlidePoint(wire.X ?? double.NaN, wire.Y ?? double.NaN));
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private sealed record Wire(string? Type, string? SessionId, string? SlideId, bool? Active, double? X, double? Y);
}
