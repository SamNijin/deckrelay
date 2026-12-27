using System.Globalization;
using System.Net;
using DeckRelay.Core.Adapters;
using DeckRelay.Core.Notes;
using DeckRelay.Core.Pointer;
using DeckRelay.Core.Preview;
using DeckRelay.Core.Session;
using DeckRelay.Server.PreviewStore;
using DeckRelay.Server.Security;
using DeckRelay.Server.Serialization;

namespace DeckRelay.Server;

/// <summary>
/// The companion without its window. Session tracking runs from <see cref="InitializeAsync"/>; the
/// network listener exists only between <see cref="StartAsync"/> and <see cref="StopAsync"/>.
/// </summary>
public sealed class CompanionHost : IAsyncDisposable
{
    private readonly IPresentationAdapter _adapter;
    private readonly TimeProvider _time;
    private readonly PreviewService _previews;
    private readonly NotesService _notes;
    private readonly MemoryPreviewStore _store = new();
    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private ProtocolListener? _listener;
    private HostOptions? _options;
    private bool _disposed;

    /// <summary>Takes ownership of <paramref name="adapter"/>.</summary>
    public CompanionHost(
        IPresentationAdapter adapter,
        TimeProvider? time = null,
        CoordinatorOptions? coordinatorOptions = null,
        PreviewOptions? previewOptions = null)
    {
        _adapter = adapter;
        _time = time ?? TimeProvider.System;
        Coordinator = new SessionCoordinator(adapter, _time, coordinatorOptions);
        _previews = new PreviewService(Coordinator, adapter, _store, previewOptions);
        _previews.DeckReady += ReportPreviews;
        _notes = new NotesService(Coordinator, adapter);
        LaserPointer = new PointerService(Coordinator, _time);
        Pairing = new PairingService(_time, Coordinator.Access);
    }

    /// <summary>Operator-facing events. Text never includes content, credentials or paths.</summary>
    public event Action<string>? Diagnostic;

    public SessionCoordinator Coordinator { get; }

    public PairingService Pairing { get; }

    public PointerService LaserPointer { get; }

    public bool IsSynthetic => _adapter.IsSynthetic;

    public bool IsRunning => _listener is not null;

    public Uri? BaseUrl => _listener?.BaseUrl;

    public Task InitializeAsync(CancellationToken cancellationToken) => Coordinator.StartAsync(cancellationToken);

    /// <summary>Opens the listener. Does nothing when it is already open.</summary>
    /// <exception cref="HostStartException">The address or port cannot be used.</exception>
    public async Task StartAsync(HostOptions options, CancellationToken cancellationToken)
    {
        await _lifecycle.WaitAsync(cancellationToken);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_listener is not null)
            {
                return;
            }

            Validate(options);
            _listener = await ProtocolListener.StartAsync(
                options, Coordinator, _previews, _notes, Pairing, LaserPointer, _time, cancellationToken);
            _options = options;
            Diagnostic?.Invoke("Connection started.");
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    /// <summary>Revokes every client, closes the listener and drops cached images. Safe to repeat.</summary>
    public async Task StopAsync()
    {
        await _lifecycle.WaitAsync();
        try
        {
            await StopCoreAsync();
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    /// <summary>Creates a fresh single-use pairing payload for the QR code.</summary>
    public QrPayload CreatePairingPayload()
    {
        var listener = _listener ?? throw new InvalidOperationException("Start the connection first.");
        var offer = Pairing.CreateOffer();
        Diagnostic?.Invoke("Pairing code created.");
        return new QrPayload(
            Protocol.Version,
            listener.BaseUrl.GetLeftPart(UriPartial.Authority),
            _options!.HostName,
            listener.CertificateFingerprint,
            offer.Secret,
            offer.ExpiresAt.UtcDateTime);
    }

    public async ValueTask DisposeAsync()
    {
        await _lifecycle.WaitAsync();
        try
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            await StopCoreAsync();
            _previews.Dispose();
            LaserPointer.Dispose();
            await Coordinator.DisposeAsync();
            await _adapter.DisposeAsync();
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    private void ReportPreviews(PreviewStatistics images)
    {
        if (images.Count > 0)
        {
            Diagnostic?.Invoke(string.Create(
                CultureInfo.InvariantCulture,
                $"{images.Count} slide images are ready. PowerPoint took {images.TotalTime.TotalSeconds / images.Count:0.0} s for each, at most {images.SlowestTime.TotalSeconds:0.0} s. Average size: {images.TotalBytes / images.Count / 1024} KB."));
        }
    }

    private async Task StopCoreAsync()
    {
        if (_listener is not { } listener)
        {
            return;
        }

        Pairing.RevokeAll();
        await listener.DisposeAsync();
        _listener = null;
        _store.RetainOnly(null, 0);
        Diagnostic?.Invoke("Connection stopped.");
    }

    private void Validate(HostOptions options)
    {
        // Loopback and plaintext exist for development, so they require content that is not real.
        var loopbackAllowed = _adapter.IsSynthetic && IPAddress.IsLoopback(options.Address);
        if (!loopbackAllowed && !LanAddresses.IsPrivate(options.Address))
        {
            throw new HostStartException(HostStartFailure.AddressNotAllowed, "Choose a private network address of this computer.");
        }

        if (options.AllowPlaintext && !loopbackAllowed)
        {
            throw new HostStartException(
                HostStartFailure.AddressNotAllowed, "Unencrypted connections are limited to synthetic content on this computer.");
        }

        if (options.Port is not (>= 1024 and <= 65535) && !(options.Port == 0 && _adapter.IsSynthetic))
        {
            throw new HostStartException(HostStartFailure.PortNotAllowed, "Choose a port between 1024 and 65535.");
        }
    }
}
