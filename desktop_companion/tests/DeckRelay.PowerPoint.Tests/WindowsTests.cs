using DeckRelay.Core.Adapters;
using DeckRelay.PowerPoint.Com;

namespace DeckRelay.PowerPoint.Tests;

public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip = "Needs Windows.";
        }
    }
}

public class WindowsTests
{
    [WindowsFact]
    public async Task Control_work_runs_before_waiting_exports_and_cancelled_work_never_runs()
    {
        using var dispatcher = new StaDispatcher();
        using var gate = new ManualResetEventSlim();
        using var cancelled = new CancellationTokenSource();
        var order = new List<string>();
        Task<bool> Add(string name, WorkPriority priority, CancellationToken token = default) => dispatcher.InvokeAsync(
            () =>
            {
                order.Add(name);
                return true;
            },
            priority,
            token);

        var blocker = dispatcher.InvokeAsync(
            () =>
            {
                gate.Wait();
                return Thread.CurrentThread.GetApartmentState();
            },
            WorkPriority.Control,
            default);
        var export = Add("export", WorkPriority.Background);
        var late = Add("late", WorkPriority.Control, cancelled.Token);
        var control = Add("control", WorkPriority.Control);
        await cancelled.CancelAsync();
        gate.Set();

        Assert.Equal(ApartmentState.STA, await blocker);
        await Task.WhenAll(export, control);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => late);
        Assert.Equal(["control", "export"], order);
    }

    [WindowsFact]
    public async Task Adapter_reports_missing_powerpoint_without_starting_it()
    {
        await using var adapter = new PowerPointAdapter();
        var reading = await adapter.ReadAsync(CancellationToken.None);
        if (Type.GetTypeFromProgID("PowerPoint.Application") is null)
        {
            Assert.Equal((AdapterStatus.Unavailable, "presentation_app_not_installed"), (reading.Status, reading.Reason));
        }

        var failure = await Assert.ThrowsAsync<AdapterException>(() => adapter.NavigateAsync("none", 1, CancellationToken.None));
        Assert.Equal(AdapterFailure.Disconnected, failure.Failure);
    }
}
