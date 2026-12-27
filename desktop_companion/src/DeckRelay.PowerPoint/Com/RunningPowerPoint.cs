namespace DeckRelay.PowerPoint.Com;

/// <summary>Finds the PowerPoint the user opened, without starting or disturbing it.</summary>
internal interface IRunningPowerPoint
{
    bool IsInstalled { get; }

    /// <summary>Whether a main or slideshow window is visible. Does not call PowerPoint.</summary>
    bool HasWindow { get; }

    /// <summary>Returns the application object, or null when Windows does not offer it.</summary>
    object? Connect();
}

internal sealed class RunningPowerPoint : IRunningPowerPoint
{
    private const string ProgId = "PowerPoint.Application";

    /// <summary>Window classes of the editor and of a full-screen show. The splash screen has another one.</summary>
    private static readonly string[] WindowClasses = ["PPTFrameClass", "screenClass"];

    public bool IsInstalled => NativeMethods.CLSIDFromProgID(ProgId, out _) >= 0;

    public bool HasWindow => WindowClasses.Any(HasVisibleWindow);

    public object? Connect() =>
        NativeMethods.CLSIDFromProgID(ProgId, out var classId) >= 0
        && NativeMethods.GetActiveObject(ref classId, IntPtr.Zero, out var application) >= 0
            ? application
            : null;

    private static bool HasVisibleWindow(string windowClass)
    {
        var window = IntPtr.Zero;
        while ((window = NativeMethods.FindWindowEx(IntPtr.Zero, window, windowClass, null)) != IntPtr.Zero)
        {
            if (NativeMethods.IsWindowVisible(window))
            {
                return true;
            }
        }

        return false;
    }
}
