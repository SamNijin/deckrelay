using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DeckRelay.Core;
using DeckRelay.Core.Adapters;
using DeckRelay.Core.Annotations;
using DeckRelay.Core.Authorization;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Notes;
using DeckRelay.Core.Pointer;
using DeckRelay.Core.Session;
using DeckRelay.Core.Timer;
using DeckRelay.Server.Serialization;

namespace DeckRelay.Server.Tests;

/// <summary>Everything this host writes must equal the shared protocol/v1-examples.json.</summary>
public class ProtocolFixtureTests
{
    private static readonly JsonNode Fixtures =
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "protocol", "v1-examples.json")))!;

    private static readonly ClientAccess Presenter = new("c-1", 1, "Demo Android", ClientRole.Presenter);

    [Fact]
    public void Pairing_messages_match()
    {
        AssertMatches("qrPayload", new QrPayload(
            1,
            "https://192.168.1.10:8765",
            "Presenter-PC",
            string.Concat(Enumerable.Repeat("0123456789abcdef", 4)),
            "example-pairing-secret-not-real",
            At("2026-12-25T10:02:00Z").UtcDateTime));
        AssertMatches("pairResponse", new PairResponse(
            1, "example-token-not-real", At("2026-12-25T18:00:00Z").UtcDateTime, "Presenter-PC"));
        var request = Fixtures["pairRequest"].Deserialize<PairRequest>(Protocol.Json);
        Assert.Equal(new PairRequest(1, "example-pairing-secret-not-real", "Demo Android"), request);
    }

    [Fact]
    public void Session_states_match()
    {
        AssertMatches("waitingState", SessionStateDto.From(
            new SessionSnapshot { Revision = 10, Status = SessionStatus.Waiting }, Presenter, At("2026-12-25T09:59:50Z")));
        AssertMatches("sessionStateEvent", SessionStateEvent.From(Presenting(5, 11), Presenter, At("2026-12-25T10:12:35Z")));
        AssertMatches("afterNavigationStateEvent", SessionStateEvent.From(Presenting(6, 12), Presenter, At("2026-12-25T10:12:36Z")));
        AssertMatches("viewerStateEvent", SessionStateEvent.From(
            Presenting(6, 12), Presenter with { Number = 2, Role = ClientRole.Viewer, ControlRequested = true }, At("2026-12-25T10:12:36Z")));
        var paused = SharedTimer.StartAt(At("2026-12-25T10:00:00Z")).Pause(At("2026-12-25T10:13:00Z")) with { Minutes = 20 };
        AssertMatches("pausedTimerStateEvent", SessionStateEvent.From(
            Presenting(6, 14) with { SharedTimer = paused }, Presenter, At("2026-12-25T10:20:00Z")));
        AssertMatches("blackedOutStateEvent", SessionStateEvent.From(
            Presenting(6, 13) with { IsBlackedOut = true }, Presenter, At("2026-12-25T10:12:40Z")));
    }

    [Fact]
    public void Slide_list_matches()
    {
        // The fixture shows an excerpt of the 18 slides.
        var expected = Fixtures["slideListExcerpt"]!;
        var actual = JsonSerializer.SerializeToNode(SlideListResponse.From(Presenting(5, 11)), Protocol.Json)!;
        var ids = expected["slides"]!.AsArray().Select(slide => (string)slide!["slideId"]!).ToHashSet();
        actual["slides"] = new JsonArray(actual["slides"]!.AsArray()
            .Where(slide => ids.Contains((string)slide!["slideId"]!))
            .Select(slide => slide!.DeepClone())
            .ToArray());
        Assert.True(JsonNode.DeepEquals(expected, actual), actual.ToJsonString());
    }

    [Fact]
    public void Command_and_acknowledgements_match()
    {
        Assert.True(CommandParser.TryParse(Encoding.UTF8.GetBytes(Fixtures["gotoCommand"]!.ToJsonString()), out _, out var command));
        Assert.Equal(new PresenterCommand("example-request-001", "s-42", 11, PresenterAction.GotoSlide, "slide-6"), command);
        Assert.True(CommandParser.TryParse(Encoding.UTF8.GetBytes(Fixtures["blackoutCommand"]!.ToJsonString()), out _, out command));
        Assert.Equal(new PresenterCommand("example-request-003", "s-42", 12, PresenterAction.Blackout), command);
        Assert.True(CommandParser.TryParse(Encoding.UTF8.GetBytes(Fixtures["timerSetCommand"]!.ToJsonString()), out _, out command));
        Assert.Equal(new PresenterCommand("example-request-006", "s-42", 12, PresenterAction.TimerSet, Minutes: 20), command);
        Assert.True(CommandParser.TryParseControlRequest(
            Encoding.UTF8.GetBytes(Fixtures["controlRequest"]!.ToJsonString()), out var controlRequest));
        Assert.Equal("example-request-005", controlRequest);
        Assert.True(CommandParser.TryParse(Encoding.UTF8.GetBytes(Fixtures["drawCommand"]!.ToJsonString()), out _, out command));
        Assert.Equal((PresenterAction.Draw, StrokeColor.Red, StrokeWidth.Thin), (command!.Action, command.Stroke!.Color, command.Stroke.Width));
        Assert.Equal([new SlidePoint(0.1, 0.2), new SlidePoint(0.3, 0.4)], command.Stroke.Points);
        Assert.True(PointerMessage.TryParse(Encoding.UTF8.GetBytes(Fixtures["pointerMove"]!.ToJsonString()), out var pointing));
        Assert.Equal(new PointerMessage("s-42", "slide-6", new SlidePoint(0.25, 0.5)), pointing);
        Assert.True(PointerMessage.TryParse(Encoding.UTF8.GetBytes(Fixtures["pointerStop"]!.ToJsonString()), out pointing));
        Assert.Null(pointing.Point);
        AssertMatches("commandAck", CommandAck.From(new CommandResult("example-request-001", 12, null)));
        AssertMatches("staleCommandAck", CommandAck.From(new CommandResult(
            "example-request-002", 12, new DomainError(ErrorCode.StaleRevision, "Refresh state before navigating."))));
        AssertMatches("forbiddenCommandAck", CommandAck.From(new CommandResult(
            "example-request-004", 12, new DomainError(ErrorCode.Forbidden, "Another device controls the slideshow."))));
    }

    [Fact]
    public void Notes_match()
    {
        AssertMatches("notesResponse", NotesResponse.From(
            "s-42", 1, "slide-5", new NotesResult(NotesStatus.Available, "Explain the project goals.\nPause for questions.")));
        AssertMatches("notesDisabledResponse", NotesResponse.From("s-42", 1, "slide-5", new NotesResult(NotesStatus.Disabled, null)));
    }

    [Theory]
    [InlineData("not json", false)]
    [InlineData("[]", false)]
    [InlineData("{\"type\":\"command\"}", false)]
    [InlineData("{\"type\":\"command\",\"requestId\":7}", false)]
    [InlineData("{\"type\":\"command\",\"requestId\":\"r\",\"requestId\":\"r\"}", false)]
    [InlineData("{\"type\":\"command\",\"requestId\":\"r\",\"sessionId\":\"s\",\"expectedRevision\":1,\"action\":\"quit\"}", true)]
    [InlineData("{\"type\":\"command\",\"requestId\":\"r\",\"sessionId\":\"s\",\"expectedRevision\":1,\"action\":\"goto_slide\"}", true)]
    [InlineData("{\"type\":\"command\",\"requestId\":\"r\",\"sessionId\":\"s\",\"expectedRevision\":\"1\",\"action\":\"next\"}", true)]
    [InlineData("{\"type\":\"command\",\"requestId\":\"r\",\"sessionId\":\"s\",\"expectedRevision\":1,\"action\":\"timer_set\",\"minutes\":0}", true)]
    [InlineData("{\"type\":\"command\",\"requestId\":\"r\",\"sessionId\":\"s\",\"expectedRevision\":1,\"action\":\"timer_set\",\"minutes\":601}", true)]
    [InlineData("{\"type\":\"command\",\"requestId\":\"r\",\"sessionId\":\"s\",\"expectedRevision\":1,\"action\":\"timer_set\",\"minutes\":\"20\"}", true)]
    public void Malformed_commands_never_become_navigation(string text, bool answerable)
    {
        Assert.Equal(answerable, CommandParser.TryParse(Encoding.UTF8.GetBytes(text), out _, out var command));
        Assert.Null(command);
    }

    [Theory]
    [InlineData("red", "thin", "[0.1]")]
    [InlineData("red", "thin", "[]")]
    [InlineData("red", "thin", "[0.1,1.2]")]
    [InlineData("red", "thin", "[0.1,\"0.2\"]")]
    [InlineData("red", "thin", "{}")]
    [InlineData("pink", "thin", "[0.1,0.2]")]
    [InlineData("red", "huge", "[0.1,0.2]")]
    public void TC_F_015_01_Malformed_strokes_never_become_drawings(string color, string width, string points) =>
        AssertRefused(color, width, points);

    [Fact]
    public void TC_F_015_01_Strokes_have_a_maximum_length() =>
        AssertRefused("red", "thin", $"[{string.Join(',', Enumerable.Repeat("0.5", 2 * (Stroke.MaxPoints + 1)))}]");

    private static void AssertRefused(string color, string width, string points)
    {
        var text = $$"""{"type":"command","requestId":"r","sessionId":"s","expectedRevision":1,"action":"draw","color":"{{color}}","width":"{{width}}","points":{{points}}}""";
        Assert.True(CommandParser.TryParse(Encoding.UTF8.GetBytes(text), out _, out var command));
        Assert.Null(command);
    }

    private static void AssertMatches(string fixture, object message)
    {
        var actual = JsonSerializer.SerializeToNode(message, message.GetType(), Protocol.Json)!;
        Assert.True(JsonNode.DeepEquals(Fixtures[fixture], actual), $"{fixture}: {actual.ToJsonString()}");
    }

    private static DateTimeOffset At(string value) =>
        DateTimeOffset.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>19 slides with slide 4 hidden, as in the fixtures.</summary>
    private static SessionSnapshot Presenting(int deckIndex, long revision)
    {
        var titles = new Dictionary<int, string> { [3] = "Objectives", [5] = "Project overview", [6] = "Implementation" };
        var slides = SlideMap.From(Enumerable.Range(1, 19)
            .Select(index => new AdapterSlide($"slide-{index}", index, index == 4, titles.GetValueOrDefault(index))));
        return new SessionSnapshot
        {
            Revision = revision,
            Status = SessionStatus.Presenting,
            SessionId = "s-42",
            DeckRevision = 1,
            PresentationName = "Demo.pptx",
            Slides = slides,
            Current = slides.Find($"slide-{deckIndex}"),
            SharedTimer = SharedTimer.StartAt(At("2026-12-25T10:00:00Z")),
            Timer = new TimerAnchor(At("2026-12-25T10:00:00Z"), TimerAnchorKind.ShowBegin),
            Capabilities = new AdapterCapabilities(true, true, true, true, true, true),
            SpeakerNotesEnabled = true,
        };
    }
}
