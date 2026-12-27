using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace DeckRelay.Desktop;

/// <summary>
/// Writes unexpected errors to a local file, so a failed start can be explained. The text holds error
/// types and code locations only: messages can contain file paths or presentation names.
/// </summary>
internal static class ErrorReport
{
    public static string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeckRelay", "error.log");

    /// <summary>Replaces the previous report. Returns false when the file cannot be written.</summary>
    public static bool TryWrite(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, Describe(exception));
            return true;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    internal static string Describe(Exception exception)
    {
        var text = new StringBuilder()
            .AppendLine(CultureInfo.InvariantCulture, $"DeckRelay {typeof(ErrorReport).Assembly.GetName().Version}")
            .AppendLine(CultureInfo.InvariantCulture, $"{RuntimeInformation.OSDescription}, {RuntimeInformation.FrameworkDescription}")
            .AppendLine(CultureInfo.InvariantCulture, $"{DateTimeOffset.Now:O}");
        for (var current = exception; current is not null; current = current.InnerException)
        {
            text.AppendLine()
                .AppendLine(CultureInfo.InvariantCulture, $"{current.GetType().FullName} (0x{current.HResult:X8})")
                .Append(Locations(current));
        }

        return text.ToString();
    }

    /// <summary>File names without folders, because those belong to the computer that built the app.</summary>
    private static string Locations(Exception exception) => string.Concat(
        new StackTrace(exception, fNeedFileInfo: true).GetFrames().Select(frame =>
        {
            var method = frame.GetMethod();
            var line = frame.GetFileName() is { } file ? $" in {Path.GetFileName(file)}:{frame.GetFileLineNumber()}" : "";
            return $"   at {method?.DeclaringType?.FullName}.{method?.Name}{line}{Environment.NewLine}";
        }));
}
