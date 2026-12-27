using DeckRelay.Core.Adapters;
using DeckRelay.PowerPoint.Com;
using DeckRelay.PowerPoint.Notes;
using DeckRelay.PowerPoint.Preview;
using DeckRelay.PowerPoint.Session;

namespace DeckRelay.PowerPoint;

/// <summary>
/// Controls the slideshow of an already running desktop PowerPoint. It never starts or quits
/// PowerPoint and never changes a presentation.
/// </summary>
public sealed class PowerPointAdapter : IPresentationAdapter
{
    private const int ResetSlide = -1;

    private readonly StaDispatcher _dispatcher = new();
    private readonly SlideExporter _exporter = new();
    private readonly PowerPointSession _session;

    /// <param name="time">Clock, for tests.</param>
    /// <param name="laserPointer">Offers the pointer. Off until it has been verified with a real projector.</param>
    /// <param name="drawing">Offers drawing, under the same condition.</param>
    public PowerPointAdapter(TimeProvider? time = null, bool laserPointer = false, bool drawing = false)
    {
        _session = new PowerPointSession(() => Changed?.Invoke(), time ?? TimeProvider.System, laserPointer, drawing, new RunningPowerPoint());
    }

    public event Action? Changed;

    public bool IsSynthetic => false;

    public Task<AdapterReading> ReadAsync(CancellationToken cancellationToken) =>
        RunAsync(_session.Read, WorkPriority.Control, cancellationToken);

    public Task NavigateAsync(string showKey, int deckIndex, CancellationToken cancellationToken) => RunAsync(
        () => _session.WithShow(showKey, (scope, window, _) =>
        {
            scope.Use(window.View).GotoSlide(deckIndex, ResetSlide);
            return true;
        }),
        WorkPriority.Control,
        cancellationToken);

    public Task SetBlackoutAsync(string showKey, bool blackout, CancellationToken cancellationToken) => RunAsync(
        () => _session.WithShow(showKey, (scope, window, _) =>
        {
            scope.Use(window.View).State = blackout ? ShowRules.StateBlackScreen : ShowRules.StateRunning;
            return true;
        }),
        WorkPriority.Control,
        cancellationToken);

    public Task<PreviewImage> ExportPreviewAsync(string showKey, string slideId, int maxLongEdge, CancellationToken cancellationToken) => RunAsync(
        () => _session.WithShow<PreviewImage>(showKey, (scope, _, presentation) =>
            _exporter.Export(scope, presentation, FindSlide(scope, presentation, slideId), maxLongEdge)),
        WorkPriority.Background,
        cancellationToken);

    public Task<string> GetNotesAsync(string showKey, string slideId, CancellationToken cancellationToken) => RunAsync(
        () => _session.WithShow<string>(showKey, (scope, _, presentation) =>
            NotesReader.Read(scope, FindSlide(scope, presentation, slideId))),
        WorkPriority.Control,
        cancellationToken);

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _dispatcher.InvokeAsync(
                () =>
                {
                    _session.Detach();
                    return true;
                },
                WorkPriority.Control,
                CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(3));
        }
        catch (TimeoutException)
        {
            // PowerPoint is hung; the process exit releases the references.
        }

        await Task.Run(_dispatcher.Dispose);
        _exporter.Dispose();
    }

    private Task<T> RunAsync<T>(Func<T> operation, WorkPriority priority, CancellationToken cancellationToken) =>
        _dispatcher.InvokeAsync(() => OfficeCall.Run(operation), priority, cancellationToken);

    private static dynamic FindSlide(ComScope scope, dynamic presentation, string slideId) =>
        SlideIds.TryParse(slideId, out var id)
            ? scope.Use(scope.Use(presentation.Slides).FindBySlideID(id))
            : throw new AdapterException(AdapterFailure.SlideNotFound, "No such slide.");
}
