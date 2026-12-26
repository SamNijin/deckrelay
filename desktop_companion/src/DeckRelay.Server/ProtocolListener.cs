using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using DeckRelay.Core.Notes;
using DeckRelay.Core.Pointer;
using DeckRelay.Core.Preview;
using DeckRelay.Core.Session;
using DeckRelay.Server.Endpoints;
using DeckRelay.Server.Security;
using DeckRelay.Server.WebSockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Logging;

namespace DeckRelay.Server;

/// <summary>One run of the network listener, from bind to shutdown.</summary>
internal sealed class ProtocolListener : IAsyncDisposable
{
    private const int MaxRequestBytes = 8 * 1024;
    private const int MaxConnections = 64;

    /// <summary>Two sockets per client, because a new one overlaps the one it replaces.</summary>
    private const int MaxSockets = 2 * PairingService.MaxClients;

    private static readonly TimeSpan KeepAlive = TimeSpan.FromSeconds(10);

    private readonly WebApplication _app;
    private readonly X509Certificate2? _certificate;
    private readonly CancellationTokenSource _stopping;

    private ProtocolListener(WebApplication app, X509Certificate2? certificate, CancellationTokenSource stopping, Uri baseUrl)
    {
        _app = app;
        _certificate = certificate;
        _stopping = stopping;
        BaseUrl = baseUrl;
        CertificateFingerprint = certificate is null ? "" : HostCertificate.Fingerprint(certificate);
    }

    public Uri BaseUrl { get; }

    public string CertificateFingerprint { get; }

    public static async Task<ProtocolListener> StartAsync(
        HostOptions options,
        SessionCoordinator coordinator,
        PreviewService previews,
        NotesService notes,
        PairingService pairing,
        PointerService pointer,
        TimeProvider time,
        CancellationToken cancellationToken)
    {
        var certificate = options.AllowPlaintext ? null : HostCertificate.Create(options.Address, time.GetUtcNow());
        var stopping = new CancellationTokenSource();
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = [] });

        // Framework logs can contain request paths; the companion reports its own safe events instead.
        builder.Logging.ClearProviders();
        builder.WebHost.UseKestrelHttpsConfiguration();
        builder.WebHost.ConfigureKestrel(kestrel =>
        {
            kestrel.AddServerHeader = false;
            kestrel.Limits.MaxRequestBodySize = MaxRequestBytes;
            kestrel.Limits.MaxRequestHeadersTotalSize = MaxRequestBytes;
            kestrel.Limits.MaxConcurrentConnections = MaxConnections;
            kestrel.Limits.MaxConcurrentUpgradedConnections = MaxSockets;
            kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(10);
            kestrel.Listen(options.Address, options.Port, listen =>
            {
                listen.Protocols = HttpProtocols.Http1;
                if (certificate is not null)
                {
                    listen.UseHttps(certificate, https => https.SslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13);
                }
            });
        });
        var app = builder.Build();
        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = KeepAlive, KeepAliveTimeout = KeepAlive });
        var sockets = new SessionSocketHandler(coordinator, pointer, time, stopping.Token);
        ProtocolEndpoints.Map(app, new EndpointServices(coordinator, previews, notes, pairing, sockets, time, options.HostName));

        try
        {
            await app.StartAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            await app.DisposeAsync();
            certificate?.Dispose();
            stopping.Dispose();
            throw Translate(exception, options);
        }

        var port = new Uri(app.Urls.First()).Port;
        var scheme = certificate is null ? "http" : "https";
        return new ProtocolListener(app, certificate, stopping, new Uri($"{scheme}://{options.Address}:{port}"));
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        using (var limit = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
        {
            await _app.StopAsync(limit.Token);
        }

        await _app.DisposeAsync();
        _certificate?.Dispose();
    }

    private static Exception Translate(Exception exception, HostOptions options)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is AddressInUseException or SocketException { SocketErrorCode: SocketError.AddressAlreadyInUse })
            {
                return new HostStartException(
                    HostStartFailure.PortInUse, $"Port {options.Port} is already in use. Choose another port.", exception);
            }

            if (current is SocketException { SocketErrorCode: SocketError.AddressNotAvailable })
            {
                return new HostStartException(
                    HostStartFailure.AddressUnavailable, "That network address is no longer available. Choose another.", exception);
            }

            if (current is SocketException { SocketErrorCode: SocketError.AccessDenied })
            {
                return new HostStartException(
                    HostStartFailure.PortNotAllowed, $"Windows does not allow port {options.Port}. Choose another port.", exception);
            }
        }

        return exception;
    }
}
