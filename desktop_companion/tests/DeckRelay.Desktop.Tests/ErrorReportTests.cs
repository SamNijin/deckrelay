namespace DeckRelay.Desktop.Tests;

public class ErrorReportTests
{
    [Fact]
    public void BUG_0001_Report_names_every_error_but_leaves_out_messages()
    {
        var inner = new InvalidOperationException("C:\\private\\deck.pptx");
        var text = ErrorReport.Describe(new TypeInitializationException("Secret", inner));

        Assert.Contains("System.TypeInitializationException", text, StringComparison.Ordinal);
        Assert.Contains("System.InvalidOperationException (0x80131509)", text, StringComparison.Ordinal);
        Assert.DoesNotContain("private", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Secret", text, StringComparison.Ordinal);
    }
}
