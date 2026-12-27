using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DeckRelay.PowerPoint.Com;

/// <summary>Finds the PowerPoint the user opened, without starting or disturbing it.</summary>
internal interface IRunningPowerPoint
{
    bool IsInstalled { get; }

    /// <summary>Whether PowerPoint shows a window other than its splash screen. Does not call PowerPoint.</summary>
    bool HasWindow { get; }

    /// <summary>Returns the application object, or null when Windows does not offer it.</summary>
    object? Connect();
}

internal sealed class RunningPowerPoint : IRunningPowerPoint
{
    private const string ProgId = "PowerPoint.Application";
    private const string ProcessName = "POWERPNT";
    private const string SplashClass = "MsoSplash";

    /// <summary>The slide area of the editor and of a show. It offers PowerPoint's object model.</summary>
    private const string SlidePaneClass = "paneClassDC";

    public bool IsInstalled => NativeMethods.CLSIDFromProgID(ProgId, out _) >= 0;

    public bool HasWindow => Windows().Any();

    /// <summary>
    /// Office lists itself as running only some time after it opened, often when it first loses the
    /// focus. Until then its slide window leads to the same application object.
    /// </summary>
    public object? Connect() => FromRunningObjects() ?? FromSlideWindow();

    private static object? FromRunningObjects() =>
        NativeMethods.CLSIDFromProgID(ProgId, out var classId) >= 0
        && NativeMethods.GetActiveObject(ref classId, IntPtr.Zero, out var application) >= 0
            ? application
            : null;

    private static object? FromSlideWindow()
    {
        foreach (var pane in Windows().SelectMany(window => Descendants(window, SlidePaneClass)))
        {
            var dispatchId = new Guid("00020400-0000-0000-C000-000000000046");
            if (NativeMethods.AccessibleObjectFromWindow(pane, NativeMethods.NativeObjectModel, ref dispatchId, out var view) < 0
                || view is null)
            {
                continue;
            }

            try
            {
                return ((dynamic)view).Application;
            }
            finally
            {
                Marshal.ReleaseComObject(view);
            }
        }

        return null;
    }

    private static IEnumerable<IntPtr> Windows()
    {
        var processes = Process.GetProcessesByName(ProcessName);
        var ids = processes.Select(process => (uint)process.Id).ToHashSet();
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return ids.Count == 0
            ? []
            : Children(IntPtr.Zero, null).Where(window =>
                NativeMethods.IsWindowVisible(window)
                && NativeMethods.GetWindowThreadProcessId(window, out var id) != 0
                && ids.Contains(id)
                && ClassOf(window) != SplashClass);
    }

    private static IEnumerable<IntPtr> Descendants(IntPtr parent, string windowClass) =>
        Children(parent, windowClass).Concat(Children(parent, null).SelectMany(child => Descendants(child, windowClass)));

    private static IEnumerable<IntPtr> Children(IntPtr parent, string? windowClass)
    {
        var window = IntPtr.Zero;
        while ((window = NativeMethods.FindWindowEx(parent, window, windowClass, null)) != IntPtr.Zero)
        {
            yield return window;
        }
    }

    private static string ClassOf(IntPtr window)
    {
        var name = new char[64];
        return new string(name, 0, NativeMethods.GetClassName(window, name, name.Length));
    }
}
