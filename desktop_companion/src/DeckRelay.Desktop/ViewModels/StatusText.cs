using DeckRelay.Core.Session;

namespace DeckRelay.Desktop.ViewModels;

/// <summary>Operator wording for session states.</summary>
internal static class StatusText
{
    public static string Describe(SessionSnapshot snapshot) => snapshot.Status switch
    {
        SessionStatus.Presenting when snapshot.IsBlackedOut => "Presenting. The screen is black.",
        SessionStatus.Presenting => "Presenting",
        SessionStatus.Waiting => "Waiting for a slideshow. Start one in PowerPoint with F5.",
        SessionStatus.Unsupported => snapshot.Reason switch
        {
            "custom_show" => "Custom shows cannot be controlled. Start the full slideshow.",
            "slide_range" => "Slide ranges cannot be controlled. Set the show to all slides.",
            "multiple_shows" => "More than one slideshow is running. Close all but one.",
            "end_of_show" => "The slideshow has reached its end screen.",
            "current_slide_hidden" => "A hidden slide is showing. Move to a visible slide to continue.",
            _ => "This type of slideshow cannot be controlled.",
        },
        _ => snapshot.Reason switch
        {
            "presentation_app_not_installed" => "Desktop PowerPoint is not installed.",
            "presentation_app_busy" => "PowerPoint is busy. Close any open dialog in PowerPoint.",
            "presentation_app_not_connected" =>
                "PowerPoint is open but not connected yet. Click another window once. If that does not help, start both apps normally, not as administrator.",
            "presentation_app_unreachable" => "PowerPoint is not answering. Close any open dialog, or restart PowerPoint.",
            "starting" => "Starting…",
            _ => "PowerPoint is not running.",
        },
    };

    public static string DescribeSlide(SessionSnapshot snapshot) => snapshot.Current is { } current
        ? $"{snapshot.PresentationName}: slide {current.DeckIndex} ({current.Order} of {snapshot.Slides.Slides.Count} visible)"
        : "";
}
