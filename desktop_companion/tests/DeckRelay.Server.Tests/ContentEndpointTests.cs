using System.Net;
using System.Net.Http.Headers;
using DeckRelay.Core.Preview;
using DeckRelay.Mock;
using DeckRelay.Server.PreviewStore;

namespace DeckRelay.Server.Tests;

public class ContentEndpointTests
{
    [Fact]
    public async Task TC_F_005_02_Image_supports_etag_revalidation()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        var path = $"{fixture.SessionPath}/slides/slide-1/image?rev=1";
        using var first = await fixture.Http.GetAsync(path);
        Assert.Equal((HttpStatusCode.OK, "image/png"), (first.StatusCode, first.Content.Headers.ContentType?.MediaType));

        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.IfNoneMatch.Add(first.Headers.ETag!);
        using var second = await fixture.Http.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
        Assert.Empty(await second.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("slide-1", "image?rev=9", HttpStatusCode.Conflict, "stale_revision")]
    [InlineData("slide-4", "image?rev=1", HttpStatusCode.NotFound, "invalid_slide")]
    [InlineData("..%2f..%2fetc%2fpasswd", "image?rev=1", HttpStatusCode.NotFound, "invalid_slide")]
    [InlineData("slide-1", "image", HttpStatusCode.BadRequest, "invalid_payload")]
    [InlineData("slide-1", "notes?rev=9", HttpStatusCode.Conflict, "stale_revision")]
    [InlineData("slide-4", "notes?rev=1", HttpStatusCode.NotFound, "invalid_slide")]
    public async Task TC_F_005_02_Stale_and_invalid_requests_are_rejected(
        string slide, string resource, HttpStatusCode status, string code)
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        await fixture.Host.Coordinator.SetNotesSharingAsync(true, CancellationToken.None);
        using var response = await fixture.Http.GetAsync($"{fixture.SessionPath}/slides/{slide}/{resource}");
        Assert.Equal((status, code), (response.StatusCode, await HostFixture.ErrorCodeAsync(response)));
    }

    [Fact]
    public async Task Requests_for_an_ended_session_are_rejected()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        var old = fixture.SessionPath;
        fixture.Adapter.StartShow(SyntheticDeck.Standard);
        await fixture.RefreshAsync();
        using var replaced = await fixture.Http.GetAsync($"{old}/slides");
        Assert.Equal((HttpStatusCode.NotFound, "stale_session"), (replaced.StatusCode, await HostFixture.ErrorCodeAsync(replaced)));

        fixture.Adapter.EndShow();
        await fixture.RefreshAsync();
        using var ended = await fixture.Http.GetAsync($"{old}/slides");
        Assert.Equal((HttpStatusCode.NotFound, "no_active_session"), (ended.StatusCode, await HostFixture.ErrorCodeAsync(ended)));
    }

    [Fact]
    public async Task TC_F_008_02_Notes_need_the_operators_consent_and_are_never_cacheable()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        var path = $"{fixture.SessionPath}/slides/slide-1/notes?rev=1";
        using var off = await fixture.Http.GetAsync(path);
        Assert.Equal("disabled", (string?)(await HostFixture.JsonAsync(off))["notesStatus"]);

        await fixture.Host.Coordinator.SetNotesSharingAsync(true, CancellationToken.None);
        using var on = await fixture.Http.GetAsync(path);
        Assert.StartsWith("Synthetic notes for slide 1.", (string?)(await HostFixture.JsonAsync(on))["notesText"], StringComparison.Ordinal);
        Assert.Equal(new CacheControlHeaderValue { NoStore = true }, on.Headers.CacheControl);
    }

    [Fact]
    public async Task TC_F_008_02_Notes_text_never_appears_in_lists_state_or_events()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        using var socket = await fixture.ConnectAsync();
        await fixture.Host.Coordinator.SetNotesSharingAsync(true, CancellationToken.None);
        fixture.Adapter.NavigateExternally(6);
        await socket.WaitForSlideAsync("slide-6");

        var texts = new List<string>(socket.Received)
        {
            await fixture.Http.GetStringAsync("/api/v1/session"),
            await fixture.Http.GetStringAsync($"{fixture.SessionPath}/slides"),
        };
        Assert.All(texts, text => Assert.DoesNotContain("Synthetic notes", text, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TC_F_008_02_Revoking_during_a_notes_read_withholds_the_text()
    {
        await using var fixture = await HostFixture.StartPresentingAsync();
        await fixture.Host.Coordinator.SetNotesSharingAsync(true, CancellationToken.None);
        var reading = new TaskCompletionSource();
        var release = new TaskCompletionSource();
        fixture.Adapter.BeforeNotesReturn = () =>
        {
            reading.SetResult();
            return release.Task;
        };
        var pending = fixture.Http.GetAsync($"{fixture.SessionPath}/slides/slide-1/notes?rev=1");
        await reading.Task;
        fixture.Host.Pairing.RevokeAll();
        release.SetResult();
        using var response = await pending;
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("Synthetic notes", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public void TC_F_005_01_Store_evicts_the_least_recently_used_image_at_its_limit()
    {
        var store = new MemoryPreviewStore(maxBytes: 20);
        var preview = new StoredPreview(new byte[10], "image/png", "\"e\"");
        PreviewKey Key(int slide) => new("s", 1, $"slide-{slide}");
        store.Add(Key(1), preview);
        store.Add(Key(2), preview);
        store.Find(Key(1));
        store.Add(Key(3), preview);
        Assert.Null(store.Find(Key(2)));
        Assert.NotNull(store.Find(Key(1)));

        store.RetainOnly("other", 1);
        Assert.Equal(0, store.Count);
    }
}
