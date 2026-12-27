using DeckRelay.Core.Adapters;
using DeckRelay.PowerPoint.Com;
using DeckRelay.PowerPoint.Session;

namespace DeckRelay.PowerPoint.Tests;

/// <summary>When the session connects to PowerPoint and lets go of it, with a stand-in for PowerPoint.</summary>
public class AttachTests
{
    private readonly FakePowerPoint _powerPoint = new();
    private readonly PowerPointSession _session;

    public AttachTests() => _session = new PowerPointSession(() => { }, TimeProvider.System, false, false, _powerPoint);

    [Fact]
    public void BUG_0001_PowerPoint_is_left_alone_until_it_has_a_window()
    {
        _powerPoint.HasWindow = false;
        Expect(AdapterStatus.Unavailable, "presentation_app_not_running");
        Assert.Equal(0, _powerPoint.Connections);
    }

    [Fact]
    public void BUG_0001_Waiting_for_a_show_keeps_one_connection()
    {
        for (var poll = 0; poll < 5; poll++)
        {
            Expect(AdapterStatus.Waiting, null);
        }

        Assert.Equal(1, _powerPoint.Connections);
    }

    [Fact]
    public void BUG_0001_Closing_PowerPoint_ends_the_connection_and_reopening_makes_a_new_one()
    {
        Expect(AdapterStatus.Waiting, null);
        _powerPoint.HasWindow = false;
        Expect(AdapterStatus.Unavailable, "presentation_app_not_running");
        _powerPoint.HasWindow = true;
        Expect(AdapterStatus.Waiting, null);
        Assert.Equal(2, _powerPoint.Connections);
    }

    [Fact]
    public void An_open_PowerPoint_that_cannot_be_reached_is_not_reported_as_closed()
    {
        _powerPoint.Application = null;
        Expect(AdapterStatus.Unavailable, "presentation_app_not_connected");
    }

    [Fact]
    public void Missing_PowerPoint_is_reported()
    {
        _powerPoint.HasWindow = false;
        _powerPoint.IsInstalled = false;
        Expect(AdapterStatus.Unavailable, "presentation_app_not_installed");
    }

    private void Expect(AdapterStatus status, string? reason)
    {
        var reading = _session.Read();
        Assert.Equal((status, reason), (reading.Status, reading.Reason));
    }

    private sealed class FakePowerPoint : IRunningPowerPoint
    {
        public bool IsInstalled { get; set; } = true;

        public bool HasWindow { get; set; } = true;

        public object? Application { get; set; } = new FakeApplication();

        public int Connections { get; private set; }

        public object? Connect()
        {
            Connections++;
            return Application;
        }
    }
}

/// <summary>Public, because late-bound calls from the adapter can only reach public members.</summary>
public sealed class FakeApplication
{
    public FakeWindows SlideShowWindows { get; } = new();
}

public sealed class FakeWindows
{
    public int Count { get; }
}
