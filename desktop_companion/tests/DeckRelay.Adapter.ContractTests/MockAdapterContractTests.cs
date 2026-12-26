using DeckRelay.Core.Adapters;
using DeckRelay.Mock;

namespace DeckRelay.Adapter.ContractTests;

public sealed class MockAdapterContractTests : PresentationAdapterContract
{
    private readonly MockPresentationAdapter _adapter = new();

    protected override IPresentationAdapter Adapter => _adapter;

    protected override void StartShow() => _adapter.StartShow(SyntheticDeck.Widescreen);

    protected override void EndShow() => _adapter.EndShow();

    [Fact]
    public void TC_F_012_01_Mock_content_is_marked_as_synthetic()
    {
        Assert.True(_adapter.IsSynthetic);
        Assert.StartsWith("[MOCK]", SyntheticDeck.Widescreen.Name, StringComparison.Ordinal);
        Assert.StartsWith("[MOCK]", SyntheticDeck.Standard.Name, StringComparison.Ordinal);
    }
}
