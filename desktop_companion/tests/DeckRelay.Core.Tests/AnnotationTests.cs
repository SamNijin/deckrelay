using DeckRelay.Core.Annotations;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Pointer;

namespace DeckRelay.Core.Tests;

public class AnnotationTests
{
    private static readonly Stroke Line =
        new(StrokeColor.Red, StrokeWidth.Thin, [new SlidePoint(0.1, 0.1), new SlidePoint(0.9, 0.9)]);

    [Fact]
    public async Task TC_F_015_02_Undo_removes_the_last_stroke_and_clear_removes_all()
    {
        await using var fixture = await StartAsync();
        var blue = Line with { Color = StrokeColor.Blue };
        Assert.True((await DrawAsync(fixture, Line)).Ok);
        Assert.True((await DrawAsync(fixture, blue)).Ok);
        Assert.Equal([Line, blue], fixture.Snapshot.Drawings!.Strokes);

        Assert.True((await fixture.SendAsync(PresenterAction.UndoDrawing)).Ok);
        Assert.Equal([Line], fixture.Snapshot.Drawings!.Strokes);
        await DrawAsync(fixture, blue);
        Assert.True((await fixture.SendAsync(PresenterAction.ClearDrawings)).Ok);
        Assert.Null(fixture.Snapshot.Drawings);
        Assert.True((await fixture.SendAsync(PresenterAction.UndoDrawing)).Ok);
        Assert.Equal((0, "slide-3"), (fixture.Adapter.NavigationCount, fixture.Snapshot.Current!.SlideId));
    }

    [Fact]
    public async Task TC_F_015_02_Drawings_do_not_come_back_after_a_slide_change()
    {
        await using var fixture = await StartAsync();
        await DrawAsync(fixture, Line);
        await fixture.RefreshAsync();
        Assert.NotNull(fixture.Snapshot.Drawings);

        // Slide 4 is hidden, so the session is briefly unsupported.
        foreach (var other in new[] { 5, 4 })
        {
            await DrawAsync(fixture, Line);
            fixture.Adapter.NavigateExternally(other);
            await fixture.RefreshAsync();
            fixture.Adapter.NavigateExternally(3);
            await fixture.RefreshAsync();
            Assert.Null(fixture.Snapshot.Drawings);
        }
    }

    [Fact]
    public async Task TC_F_015_02_Black_screen_keeps_drawings_but_refuses_new_ones()
    {
        await using var fixture = await StartAsync();
        await DrawAsync(fixture, Line);
        await fixture.SendAsync(PresenterAction.Blackout);
        Assert.Equal(ErrorCode.BlackedOut, (await DrawAsync(fixture, Line)).Error!.Code);
        await fixture.SendAsync(PresenterAction.Resume);
        Assert.Single(fixture.Snapshot.Drawings!.Strokes);
    }

    [Fact]
    public async Task TC_F_015_01_Invalid_excess_and_unsupported_strokes_are_refused()
    {
        await using var fixture = await StartAsync();
        Stroke[] invalid =
        [
            Line with { Points = [] },
            Line with { Points = [new SlidePoint(0.5, 1.1)] },
            Line with { Points = [.. Enumerable.Repeat(new SlidePoint(0, 0), Stroke.MaxPoints + 1)] },
        ];
        foreach (var stroke in invalid)
        {
            Assert.Equal(ErrorCode.InvalidPayload, (await DrawAsync(fixture, stroke)).Error!.Code);
        }

        for (var count = 0; count < SlideDrawings.MaxStrokes; count++)
        {
            Assert.True((await DrawAsync(fixture, Line)).Ok);
        }

        Assert.Equal(ErrorCode.LimitReached, (await DrawAsync(fixture, Line)).Error!.Code);
        fixture.Adapter.SetDrawingSupported(false);
        await fixture.RefreshAsync();
        Assert.Equal(ErrorCode.UnsupportedSession, (await DrawAsync(fixture, Line)).Error!.Code);
    }

    [Fact]
    public async Task TC_F_015_01_A_burst_or_repeat_adds_one_stroke()
    {
        await using var fixture = await StartAsync();
        var command = fixture.Command(PresenterAction.Draw) with { Stroke = Line };
        var burst = Enumerable.Range(0, 5).Select(index => command with { RequestId = $"{index}" }).Append(command with { RequestId = "0" });
        await Task.WhenAll(burst.Select(item => fixture.Coordinator.ExecuteAsync("client", item, CoordinatorFixture.Token)));
        Assert.Single(fixture.Snapshot.Drawings!.Strokes);
    }

    private static async Task<CoordinatorFixture> StartAsync()
    {
        var fixture = new CoordinatorFixture();
        fixture.Coordinator.Access.SetConnected("client", true);
        await fixture.PresentAsync(3);
        return fixture;
    }

    private static Task<CommandResult> DrawAsync(CoordinatorFixture fixture, Stroke stroke) => fixture.Coordinator.ExecuteAsync(
        "client", fixture.Command(PresenterAction.Draw) with { Stroke = stroke }, CoordinatorFixture.Token);
}
