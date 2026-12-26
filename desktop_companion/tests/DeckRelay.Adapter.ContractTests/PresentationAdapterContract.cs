using System.Buffers.Binary;
using DeckRelay.Core.Adapters;

namespace DeckRelay.Adapter.ContractTests;

/// <summary>
/// Behavior every engine must share. Derive a class per adapter; each driver must be able to run a
/// 16:9 deck of at least five slides in which slide 4 is hidden and slide 2 has blank notes.
/// </summary>
public abstract class PresentationAdapterContract
{
    protected abstract IPresentationAdapter Adapter { get; }

    private static CancellationToken Token => CancellationToken.None;

    protected abstract void StartShow();

    protected abstract void EndShow();

    [Fact]
    public async Task TC_F_012_01_No_show_reads_as_waiting()
    {
        var reading = await Adapter.ReadAsync(Token);
        Assert.Equal((AdapterStatus.Waiting, null), (reading.Status, reading.ShowKey));
        Assert.Equal(AdapterCapabilities.None, reading.Capabilities);
    }

    [Fact]
    public async Task TC_F_012_01_Reading_lists_the_whole_deck_with_one_based_indexes()
    {
        StartShow();
        var reading = await Adapter.ReadAsync(Token);
        Assert.Equal(AdapterStatus.Presenting, reading.Status);
        Assert.Equal(Enumerable.Range(1, reading.Slides.Count), reading.Slides.Select(slide => slide.DeckIndex));
        Assert.Equal(reading.Slides.Count, reading.Slides.Select(slide => slide.SlideId).Distinct().Count());
        Assert.Contains(reading.Slides, slide => slide.SlideId == reading.CurrentSlideId);
        Assert.True(reading.Slides[3].IsHidden);
    }

    [Fact]
    public async Task TC_F_012_01_Restarting_the_same_deck_changes_the_show_key()
    {
        StartShow();
        var first = await Adapter.ReadAsync(Token);
        EndShow();
        StartShow();
        Assert.NotEqual(first.ShowKey, (await Adapter.ReadAsync(Token)).ShowKey);
    }

    [Fact]
    public async Task TC_F_012_01_Navigation_uses_deck_indexes_and_raises_a_hint()
    {
        StartShow();
        var reading = await Adapter.ReadAsync(Token);
        var hinted = new TaskCompletionSource();
        Adapter.Changed += () => hinted.TrySetResult();
        await Adapter.NavigateAsync(reading.ShowKey!, 5, Token);
        await hinted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(reading.Slides[4].SlideId, (await Adapter.ReadAsync(Token)).CurrentSlideId);
    }

    [Fact]
    public async Task TC_F_016_01_Blackout_keeps_the_slide_and_is_repeatable()
    {
        StartShow();
        var before = await Adapter.ReadAsync(Token);
        Assert.True(before.Capabilities.Blackout);
        Assert.False(before.IsBlackedOut);
        foreach (var blackout in new[] { true, true, false, false })
        {
            await Adapter.SetBlackoutAsync(before.ShowKey!, blackout, Token);
            var reading = await Adapter.ReadAsync(Token);
            Assert.Equal((blackout, before.CurrentSlideId), (reading.IsBlackedOut, reading.CurrentSlideId));
        }
    }

    [Fact]
    public async Task TC_F_012_01_Calls_for_an_ended_show_fail_as_disconnected()
    {
        StartShow();
        var reading = await Adapter.ReadAsync(Token);
        EndShow();
        var slide = reading.CurrentSlideId!;
        foreach (var call in new Func<Task>[]
        {
            () => Adapter.NavigateAsync(reading.ShowKey!, 1, Token),
            () => Adapter.SetBlackoutAsync(reading.ShowKey!, true, Token),
            () => Adapter.ExportPreviewAsync(reading.ShowKey!, slide, 640, Token),
            () => Adapter.GetNotesAsync(reading.ShowKey!, slide, Token),
        })
        {
            Assert.Equal(AdapterFailure.Disconnected, (await Assert.ThrowsAsync<AdapterException>(call)).Failure);
        }
    }

    [Fact]
    public async Task TC_F_012_01_Preview_keeps_the_aspect_ratio_within_the_limit()
    {
        StartShow();
        var reading = await Adapter.ReadAsync(Token);
        var image = await Adapter.ExportPreviewAsync(reading.ShowKey!, reading.CurrentSlideId!, 640, Token);
        Assert.Equal("image/png", image.ContentType);
        var width = BinaryPrimitives.ReadInt32BigEndian(image.Content.AsSpan(16));
        var height = BinaryPrimitives.ReadInt32BigEndian(image.Content.AsSpan(20));
        Assert.Equal((640, 360), (width, height));
    }

    [Fact]
    public async Task TC_F_012_01_Blank_notes_are_an_empty_string()
    {
        StartShow();
        var reading = await Adapter.ReadAsync(Token);
        Assert.Equal("", await Adapter.GetNotesAsync(reading.ShowKey!, reading.Slides[1].SlideId, Token));
        Assert.NotEqual("", await Adapter.GetNotesAsync(reading.ShowKey!, reading.Slides[0].SlideId, Token));
    }
}
