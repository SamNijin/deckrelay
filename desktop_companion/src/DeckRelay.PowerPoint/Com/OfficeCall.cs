using System.Runtime.InteropServices;
using DeckRelay.Core.Adapters;
using Microsoft.CSharp.RuntimeBinder;

namespace DeckRelay.PowerPoint.Com;

/// <summary>Runs an Office operation, retries only calls Office refused to start, and classifies failures.</summary>
internal static class OfficeCall
{
    private const int CallRejected = unchecked((int)0x80010001);
    private const int RetryLater = unchecked((int)0x8001010A);
    private const int Disconnected = unchecked((int)0x80010108);
    private const int ServerDied = unchecked((int)0x80010007);
    private const int ServerUnavailable = unchecked((int)0x800706BA);
    private const int CallFailed = unchecked((int)0x800706BE);
    private const int MaxAttempts = 8;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(50);

    public static T Run<T>(Func<T> operation)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return operation();
            }
            catch (COMException exception) when (IsRefused(exception.HResult) && attempt < MaxAttempts)
            {
                Thread.Sleep(RetryDelay);
            }
            catch (COMException exception)
            {
                throw new AdapterException(Classify(exception.HResult), "PowerPoint did not complete the call.", exception);
            }
            catch (Exception exception) when (exception is RuntimeBinderException or InvalidComObjectException or InvalidCastException)
            {
                throw new AdapterException(AdapterFailure.Failed, "PowerPoint returned an unexpected object.", exception);
            }
        }
    }

    internal static AdapterFailure Classify(int result) => result switch
    {
        _ when IsRefused(result) => AdapterFailure.Busy,
        Disconnected or ServerDied or ServerUnavailable or CallFailed => AdapterFailure.Disconnected,
        _ => AdapterFailure.Failed,
    };

    /// <summary>Office returned before doing anything, so repeating the call is safe.</summary>
    private static bool IsRefused(int result) => result is CallRejected or RetryLater;
}
