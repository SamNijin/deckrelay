using System.Net;
using System.Text.Json;
using DeckRelay.Core;
using DeckRelay.Core.Notes;
using DeckRelay.Core.Preview;
using DeckRelay.Core.Session;
using DeckRelay.Server.Security;
using DeckRelay.Server.Serialization;
using DeckRelay.Server.WebSockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DeckRelay.Server.Endpoints;

internal sealed record EndpointServices(
    SessionCoordinator Coordinator,
    PreviewService Previews,
    NotesService Notes,
    PairingService Pairing,
    SessionSocketHandler Sockets,
    TimeProvider Time,
    string HostName);

internal static class ProtocolEndpoints
{
    private const int MaxClientNameLength = 64;

    public static void Map(IEndpointRouteBuilder routes, EndpointServices services)
    {
        var api = routes.MapGroup("/api/v1").AddEndpointFilter(HandleErrorsAsync);
        api.MapPost("/pair", (Delegate)((HttpContext context) => PairAsync(context, services)));

        var authorized = api.MapGroup("").AddEndpointFilter((context, next) => AuthorizeAsync(context, next, services.Pairing));
        authorized.MapGet("/session", (HttpContext context) => Session(context, services));
        authorized.MapGet("/sessions/{sessionId}/slides", (string sessionId) =>
            Results.Json(SlideListResponse.From(services.Coordinator.RequireSession(sessionId)), Protocol.Json));
        authorized.MapGet("/sessions/{sessionId}/slides/{slideId}/image", (HttpContext context, string sessionId, string slideId, string? rev) =>
            ImageAsync(context, services, sessionId, slideId, rev));
        authorized.MapGet("/sessions/{sessionId}/slides/{slideId}/notes", (HttpContext context, string sessionId, string slideId, string? rev) =>
            NotesAsync(context, services, sessionId, slideId, rev));
        authorized.MapGet("/ws", (Delegate)((HttpContext context) => SocketAsync(context, services)));
    }

    private static async Task<IResult> PairAsync(HttpContext context, EndpointServices services)
    {
        PairRequest? request;
        try
        {
            request = await JsonSerializer.DeserializeAsync<PairRequest>(context.Request.Body, Protocol.Json, context.RequestAborted);
        }
        catch (JsonException)
        {
            request = null;
        }

        var name = request?.ClientName?.Trim();
        if (request is not { ProtocolVersion: Protocol.Version, PairingSecret.Length: > 0 and <= 256 }
            || name is not { Length: > 0 and <= MaxClientNameLength }
            || name.Any(char.IsControl))
        {
            return Error(StatusCodes.Status400BadRequest, "invalid_payload", "The pairing request is not valid for protocol version 1.");
        }

        var outcome = services.Pairing.Redeem(request.PairingSecret, name, context.Connection.RemoteIpAddress ?? IPAddress.None);
        return outcome.Failure switch
        {
            null => Results.Json(
                new PairResponse(Protocol.Version, outcome.AccessToken!, outcome.Grant!.ExpiresAt.UtcDateTime, services.HostName),
                Protocol.Json),
            PairingFailure.DeviceLimit => Error(
                StatusCodes.Status409Conflict, "device_limit", "Too many devices are paired. Revoke one on the computer first."),
            PairingFailure.Throttled => Error(
                StatusCodes.Status429TooManyRequests, "throttled", "Too many failed attempts. Wait a minute and try again."),
            _ => Error(StatusCodes.Status401Unauthorized, "unauthorized", "The pairing code is invalid, used or expired."),
        };
    }

    private static IResult Session(HttpContext context, EndpointServices services) =>
        services.Coordinator.Access.Find(Grant(context).ClientId) is { } access
            ? Results.Json(SessionStateDto.From(services.Coordinator.Snapshot, access, services.Time.GetUtcNow()), Protocol.Json)
            : Unauthorized();

    private static async Task<IResult> ImageAsync(
        HttpContext context, EndpointServices services, string sessionId, string slideId, string? rev)
    {
        var preview = await services.Previews.GetAsync(sessionId, slideId, Revision(rev), context.RequestAborted);
        context.Response.Headers.CacheControl = "private, no-cache";
        context.Response.Headers.ETag = preview.ETag;
        var known = context.Request.Headers.IfNoneMatch.ToString().Split(',', StringSplitOptions.TrimEntries);
        return known.Contains(preview.ETag)
            ? Results.StatusCode(StatusCodes.Status304NotModified)
            : Results.Bytes(preview.Content, preview.ContentType);
    }

    private static async Task<IResult> NotesAsync(
        HttpContext context, EndpointServices services, string sessionId, string slideId, string? rev)
    {
        var revision = Revision(rev);
        var result = await services.Notes.GetAsync(
            Grant(context).ClientId, sessionId, slideId, revision, context.RequestAborted);
        return Results.Json(NotesResponse.From(sessionId, revision, slideId, result), Protocol.Json);
    }

    private static async Task<IResult> SocketAsync(HttpContext context, EndpointServices services)
    {
        // Browsers always send Origin; no browser client exists, so refuse cross-site attempts.
        if (context.Request.Headers.Origin.Count > 0)
        {
            return Error(StatusCodes.Status403Forbidden, "unauthorized", "Browser connections are not supported.");
        }

        if (!context.WebSockets.IsWebSocketRequest)
        {
            return Error(StatusCodes.Status400BadRequest, "invalid_payload", "A WebSocket upgrade is required.");
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        await services.Sockets.RunAsync(socket, Grant(context), context.RequestAborted);
        return Results.Empty;
    }

    private static async ValueTask<object?> AuthorizeAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next, PairingService pairing)
    {
        var http = context.HttpContext;
        if (pairing.Authenticate(http.Request.Headers.Authorization) is not { } grant)
        {
            return Unauthorized();
        }

        http.Items[typeof(ClientGrant)] = grant;
        var result = await next(context);

        // Revocation while the engine was reading must win over the finished read.
        return grant.Ended.IsCancellationRequested && !http.WebSockets.IsWebSocketRequest ? Unauthorized() : result;
    }

    private static async ValueTask<object?> HandleErrorsAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        try
        {
            return await next(context);
        }
        catch (DomainException exception)
        {
            return Results.Json(new ErrorResponse(ErrorDto.From(exception.Error)), Protocol.Json, statusCode: Status(exception.Error.Code));
        }
    }

    private static int Status(ErrorCode code) => code switch
    {
        ErrorCode.InvalidPayload => StatusCodes.Status400BadRequest,
        ErrorCode.Forbidden => StatusCodes.Status403Forbidden,
        ErrorCode.NoActiveSession or ErrorCode.StaleSession or ErrorCode.InvalidSlide => StatusCodes.Status404NotFound,
        ErrorCode.PreviewUnavailable or ErrorCode.Busy => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status409Conflict,
    };

    private static int Revision(string? value) =>
        int.TryParse(value, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var revision)
            ? revision
            : throw new DomainException(ErrorCode.InvalidPayload, "A numeric rev parameter is required.");

    private static ClientGrant Grant(HttpContext context) => (ClientGrant)context.Items[typeof(ClientGrant)]!;

    private static IResult Unauthorized() =>
        Error(StatusCodes.Status401Unauthorized, "unauthorized", "Pair this device again.");

    private static IResult Error(int status, string code, string message) =>
        Results.Json(new ErrorResponse(new ErrorDto(code, message)), Protocol.Json, statusCode: status);
}
