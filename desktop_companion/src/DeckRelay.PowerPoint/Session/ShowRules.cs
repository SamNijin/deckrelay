namespace DeckRelay.PowerPoint.Session;

/// <summary>Plain values read from the one running show.</summary>
internal sealed record ShowFacts(int ViewState, int ShowType, int RangeType, bool IsNamedShow);

/// <summary>Decides whether a show is the standard linear kind that can be controlled safely.</summary>
internal static class ShowRules
{
    // Values of PpSlideShowState, PpSlideShowType and PpSlideShowRangeType.
    public const int StateRunning = 1;
    public const int StateBlackScreen = 3;
    private const int StateDone = 5;
    private const int TypeSpeaker = 1;
    private const int TypeWindow = 2;
    private const int RangeAll = 1;

    public const string MultipleShows = "multiple_shows";

    /// <summary>Returns a machine-readable reason, or null when the show is supported.</summary>
    public static string? UnsupportedReason(ShowFacts facts) => facts switch
    {
        { IsNamedShow: true } => "custom_show",
        { RangeType: not RangeAll } => "slide_range",
        { ShowType: not (TypeSpeaker or TypeWindow) } => "unsupported_show_type",
        { ViewState: StateDone } => "end_of_show",
        _ => null,
    };
}
