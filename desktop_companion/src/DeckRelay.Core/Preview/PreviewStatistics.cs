namespace DeckRelay.Core.Preview;

/// <summary>How long the images of one deck revision took and how large they are.</summary>
public sealed record PreviewStatistics
{
    public int Count { get; private init; }

    public TimeSpan TotalTime { get; private init; }

    public TimeSpan SlowestTime { get; private init; }

    public long TotalBytes { get; private init; }

    public PreviewStatistics With(TimeSpan time, long bytes) => new()
    {
        Count = Count + 1,
        TotalTime = TotalTime + time,
        SlowestTime = time > SlowestTime ? time : SlowestTime,
        TotalBytes = TotalBytes + bytes,
    };
}
