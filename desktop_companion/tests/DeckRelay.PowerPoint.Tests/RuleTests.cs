using DeckRelay.Core.Adapters;
using DeckRelay.PowerPoint.Com;
using DeckRelay.PowerPoint.Notes;
using DeckRelay.PowerPoint.Preview;
using DeckRelay.PowerPoint.Session;

namespace DeckRelay.PowerPoint.Tests;

public class RuleTests
{
    [Theory]
    [InlineData(1, 1, 1, false, null)]
    [InlineData(2, 1, 1, false, null)]
    [InlineData(3, 2, 1, false, null)]
    [InlineData(5, 1, 1, false, "end_of_show")]
    [InlineData(1, 3, 1, false, "unsupported_show_type")]
    [InlineData(1, 1, 2, false, "slide_range")]
    [InlineData(1, 1, 3, false, "slide_range")]
    [InlineData(1, 1, 1, true, "custom_show")]
    public void TC_F_002_01_Only_standard_linear_shows_are_supported(int state, int type, int range, bool named, string? reason) =>
        Assert.Equal(reason, ShowRules.UnsupportedReason(new ShowFacts(state, type, range, named)));

    [Theory]
    [InlineData("First\rSecond", "First\nSecond")]
    [InlineData("Soft\vbreak", "Soft\nbreak")]
    [InlineData("Blank\r\rline\r", "Blank\n\nline")]
    [InlineData("Tab\tand\u0001control", "Tab\tandcontrol")]
    [InlineData("", "")]
    public void TC_F_008_01_Notes_keep_paragraphs_as_plain_text(string source, string expected) =>
        Assert.Equal(expected, NotesReader.Normalize(source));

    [Theory]
    [InlineData(960, 540, 1280, 720)]
    [InlineData(720, 540, 1280, 960)]
    [InlineData(540, 960, 720, 1280)]
    public void TC_F_005_01_Export_size_keeps_the_aspect_ratio(float width, float height, int expectedWidth, int expectedHeight) =>
        Assert.Equal((expectedWidth, expectedHeight), SlideExporter.Fit(width, height, 1280));

    [Theory]
    [InlineData(1920, 1080, 960, 540, 100, 0, 1920, 1080)]
    [InlineData(1920, 1080, 720, 540, 340, 0, 1440, 1080)]
    [InlineData(1280, 1024, 960, 540, 100, 152, 1280, 720)]
    public void TC_F_014_01_Pointer_area_leaves_out_the_black_bars(
        int windowWidth, int windowHeight, float width, float height, int x, int y, int expectedWidth, int expectedHeight) =>
        Assert.Equal(
            new ScreenArea(x, y, expectedWidth, expectedHeight),
            SlideAreaReader.Fit(new ScreenArea(100, 0, windowWidth, windowHeight), width, height));

    [Fact]
    public void TC_F_014_01_An_empty_window_has_no_pointer_area() =>
        Assert.Null(SlideAreaReader.Fit(new ScreenArea(0, 0, 0, 0), 960, 540));

    [Theory]
    [InlineData("slide-256", true, 256)]
    [InlineData("slide-", false, 0)]
    [InlineData("slide--1", false, 0)]
    [InlineData("256", false, 0)]
    public void Slide_ids_parse_strictly(string value, bool valid, int id)
    {
        Assert.Equal(valid, SlideIds.TryParse(value, out var parsed));
        Assert.Equal(id, parsed);
    }

    [Theory]
    [InlineData(0x80010001, AdapterFailure.Busy)]
    [InlineData(0x8001010A, AdapterFailure.Busy)]
    [InlineData(0x800706BA, AdapterFailure.Disconnected)]
    [InlineData(0x80010108, AdapterFailure.Disconnected)]
    [InlineData(0x80004005, AdapterFailure.Failed)]
    public void Office_errors_are_classified(uint result, AdapterFailure expected) =>
        Assert.Equal(expected, OfficeCall.Classify(unchecked((int)result)));
}
