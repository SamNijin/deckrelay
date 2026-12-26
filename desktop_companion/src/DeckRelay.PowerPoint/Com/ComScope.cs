using System.Runtime.InteropServices;

namespace DeckRelay.PowerPoint.Com;

/// <summary>Releases the COM references taken during one operation, newest first.</summary>
internal sealed class ComScope : IDisposable
{
    private readonly Stack<object> _references = new();

    /// <summary>Tracks a reference and returns it for late-bound use.</summary>
    public dynamic Use(object reference)
    {
        _references.Push(reference);
        return reference;
    }

    public void Dispose()
    {
        while (_references.TryPop(out var reference))
        {
            if (Marshal.IsComObject(reference))
            {
                Marshal.ReleaseComObject(reference);
            }
        }
    }
}
