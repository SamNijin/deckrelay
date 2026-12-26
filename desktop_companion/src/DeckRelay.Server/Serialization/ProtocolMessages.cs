using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using DeckRelay.Core;
using DeckRelay.Core.Annotations;
using DeckRelay.Core.Authorization;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Notes;
using DeckRelay.Core.Pointer;
using DeckRelay.Core.Session;
using DeckRelay.Core.Timer;

namespace DeckRelay.Server.Serialization;

/// <summary>Protocol v1 wire shapes. Mapping happens here so domain types can change independently.</summary>
public static class Protocol
{
    public const int Version = 1;

    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
    };

    /// <summary>Enum names are the wire values in snake_case, e.g. StaleRevision is stale_revision.</summary>
    public static string Wire<T>(T value)
        where T : struct, Enum => JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());
}

public sealed record QrPayload(
    int ProtocolVersion, string BaseUrl, string HostName, string CertSha256, string PairingSecret, DateTime ExpiresAt);

public sealed record PairRequest(int? ProtocolVersion, string? PairingSecret, string? ClientName);

public sealed record PairResponse(int ProtocolVersion, string AccessToken, DateTime ExpiresAt, string HostName);

public sealed record ErrorDto(string Code, string Message)
{
    public static ErrorDto From(DomainError error) => new(Protocol.Wire(error.Code), error.Message);
}

public sealed record ErrorResponse(ErrorDto Error);

public sealed record CapabilitiesDto(bool Navigate, bool Preview, bool SpeakerNotes, bool Blackout, bool SharedTimer, bool LaserPointer, bool Drawing);

/// <summary>The shared clock as of the state's server time.</summary>
public sealed record SharedTimerDto(bool Running, long ElapsedMs, int? Minutes, bool WasReset);

public sealed record SessionStateDto(
    int ProtocolVersion,
    string? SessionId,
    long Revision,
    int DeckRevision,
    string Status,
    string? PresentationName,
    int TotalVisibleSlides,
    string? CurrentSlideId,
    int? CurrentDeckIndex,
    int? CurrentOrder,
    string? PreviousSlideId,
    string? NextSlideId,
    DateTime? StartedAt,
    string? Reason,
    DateTime ServerTime,
    string? TimerAnchor,
    CapabilitiesDto Capabilities,
    bool SpeakerNotesEnabled,
    bool BlackedOut,
    string Role,
    int DeviceNumber,
    bool ControlRequested,
    SharedTimerDto? SharedTimer,
    int DrawingCount)
{
    /// <summary>
    /// State as one client may use it. Capabilities exclude what its role forbids, so apps that do
    /// not know roles also switch those controls off.
    /// </summary>
    public static SessionStateDto From(SessionSnapshot snapshot, ClientAccess access, DateTimeOffset serverTime) => new(
        Protocol.Version,
        snapshot.SessionId,
        snapshot.Revision,
        snapshot.DeckRevision,
        Protocol.Wire(snapshot.Status),
        snapshot.PresentationName,
        snapshot.Slides.Slides.Count,
        snapshot.Current?.SlideId,
        snapshot.Current?.DeckIndex,
        snapshot.Current?.Order,
        snapshot.Previous?.SlideId,
        snapshot.Next?.SlideId,
        snapshot.Timer?.StartedAt.UtcDateTime,
        snapshot.Reason,
        serverTime.UtcDateTime,
        snapshot.Timer is { } timer ? Protocol.Wire(timer.Kind) : null,
        new CapabilitiesDto(
            snapshot.Capabilities.Navigate && access.CanControl,
            snapshot.Capabilities.Preview,
            snapshot.Capabilities.SpeakerNotes,
            snapshot.Capabilities.Blackout && access.CanControl,
            snapshot.SharedTimer is not null && access.CanControl,
            snapshot.Capabilities.LaserPointer && access.CanControl,
            snapshot.Capabilities.Drawing && access.CanControl),
        snapshot.SpeakerNotesEnabled && access.CanReadNotes,
        snapshot.IsBlackedOut,
        Protocol.Wire(access.Role),
        access.Number,
        access.ControlRequested,
        snapshot.SharedTimer is { } shared
            ? new SharedTimerDto(shared.IsRunning, (long)shared.ElapsedAt(serverTime).TotalMilliseconds, shared.Minutes, shared.WasReset)
            : null,
        snapshot.Drawings?.Strokes.Count ?? 0);
}

public sealed record SessionStateEvent(string Type, SessionStateDto State)
{
    public static SessionStateEvent From(SessionSnapshot snapshot, ClientAccess access, DateTimeOffset serverTime) =>
        new("session_state", SessionStateDto.From(snapshot, access, serverTime));
}

public sealed record SlideSummaryDto(string SlideId, int DeckIndex, int Order, string? Title, string ImagePath);

public sealed record SlideListResponse(string SessionId, int DeckRevision, IReadOnlyList<SlideSummaryDto> Slides)
{
    public static SlideListResponse From(SessionSnapshot snapshot) => new(
        snapshot.SessionId!,
        snapshot.DeckRevision,
        snapshot.Slides.Slides.Select(slide => new SlideSummaryDto(
            slide.SlideId,
            slide.DeckIndex,
            slide.Order,
            slide.Title,
            $"/api/v1/sessions/{snapshot.SessionId}/slides/{slide.SlideId}/image?rev={snapshot.DeckRevision}")).ToArray());
}

public sealed record NotesResponse(string SessionId, int DeckRevision, string SlideId, string NotesStatus, string? NotesText)
{
    public static NotesResponse From(string sessionId, int deckRevision, string slideId, NotesResult result) =>
        new(sessionId, deckRevision, slideId, Protocol.Wire(result.Status), result.Text);
}

public sealed record CommandAck(string Type, string RequestId, bool Ok, long StateRevision, ErrorDto? Error)
{
    public static CommandAck From(CommandResult result) => new(
        "command_ack",
        result.RequestId,
        result.Ok,
        result.StateRevision,
        result.Error is null ? null : ErrorDto.From(result.Error));
}

/// <summary>Validates an incoming WebSocket command field by field.</summary>
public static class CommandParser
{
    private const int MaxIdLength = 128;

    /// <summary>
    /// Returns false when the message cannot be answered at all. A null command with a request ID
    /// means it can be answered with invalid_payload.
    /// </summary>
    public static bool TryParse(ReadOnlySpan<byte> message, out string requestId, out PresenterCommand? command)
    {
        requestId = "";
        command = null;
        JsonObject? body;
        try
        {
            body = JsonNode.Parse(message) as JsonObject;
            if (body is null || Text(body, "requestId") is not { } id)
            {
                return false;
            }

            requestId = id;
            PresenterAction? action = Text(body, "action") switch
            {
                "next" => PresenterAction.Next,
                "previous" => PresenterAction.Previous,
                "goto_slide" => PresenterAction.GotoSlide,
                "blackout" => PresenterAction.Blackout,
                "resume" => PresenterAction.Resume,
                "timer_set" => PresenterAction.TimerSet,
                "timer_pause" => PresenterAction.TimerPause,
                "timer_resume" => PresenterAction.TimerResume,
                "timer_reset" => PresenterAction.TimerReset,
                "draw" => PresenterAction.Draw,
                "undo_drawing" => PresenterAction.UndoDrawing,
                "clear_drawings" => PresenterAction.ClearDrawings,
                _ => null,
            };
            var slideId = Text(body, "slideId");
            if (Text(body, "type") == "command"
                && Text(body, "sessionId") is { } sessionId
                && body["expectedRevision"] is JsonValue number
                && number.TryGetValue<long>(out var revision)
                && action is { } known
                && (known != PresenterAction.GotoSlide || slideId is not null)
                && TryMinutes(body, out var minutes))
            {
                var stroke = known == PresenterAction.Draw ? ReadStroke(body) : null;
                if (known == PresenterAction.Draw && stroke is null)
                {
                    return true;
                }

                command = new PresenterCommand(requestId, sessionId, revision, known, slideId, minutes, stroke);
            }

            return true;
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            // ArgumentException covers duplicate property names.
            return false;
        }
    }

    /// <summary>Absent or null means no planned length. Anything else must be in range.</summary>
    private static bool TryMinutes(JsonObject body, out int? minutes)
    {
        minutes = null;
        if (body["minutes"] is not { } node)
        {
            return true;
        }

        if (node is JsonValue value && value.TryGetValue<int>(out var number) && number is >= 1 and <= SharedTimer.MaxMinutes)
        {
            minutes = number;
            return true;
        }

        return false;
    }

    /// <summary>Returns null unless color, width and every point are valid.</summary>
    private static Stroke? ReadStroke(JsonObject body)
    {
        StrokeColor? color = Text(body, "color") switch
        {
            "red" => StrokeColor.Red,
            "blue" => StrokeColor.Blue,
            "green" => StrokeColor.Green,
            "yellow" => StrokeColor.Yellow,
            _ => null,
        };
        StrokeWidth? width = Text(body, "width") switch
        {
            "thin" => StrokeWidth.Thin,
            "thick" => StrokeWidth.Thick,
            _ => null,
        };
        if (color is null || width is null || body["points"] is not JsonArray numbers
            || numbers.Count % 2 != 0 || numbers.Count > 2 * Stroke.MaxPoints)
        {
            return null;
        }

        var points = new SlidePoint[numbers.Count / 2];
        for (var index = 0; index < points.Length; index++)
        {
            if (numbers[2 * index] is not JsonValue x || !x.TryGetValue<double>(out var left)
                || numbers[(2 * index) + 1] is not JsonValue y || !y.TryGetValue<double>(out var top))
            {
                return null;
            }

            points[index] = new SlidePoint(left, top);
        }

        var stroke = new Stroke(color.Value, width.Value, points);
        return stroke.IsValid ? stroke : null;
    }

    /// <summary>Recognizes a viewer's request for control, which needs no session or revision.</summary>
    public static bool TryParseControlRequest(ReadOnlySpan<byte> message, out string requestId)
    {
        requestId = "";
        try
        {
            if (JsonNode.Parse(message) is JsonObject body
                && Text(body, "type") == "control_request"
                && Text(body, "requestId") is { } id)
            {
                requestId = id;
                return true;
            }
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            // Not a request; the command parser decides how to answer.
        }

        return false;
    }

    private static string? Text(JsonObject body, string name) =>
        body[name] is JsonValue value && value.TryGetValue<string>(out var text) && text.Length is > 0 and <= MaxIdLength
            ? text
            : null;
}
