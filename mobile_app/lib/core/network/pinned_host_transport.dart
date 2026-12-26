import 'dart:async';
import 'dart:io';
import 'dart:typed_data';

import '../security/host_credential.dart';
import 'host_transport.dart';
import 'pinned_http_client.dart';

const _pingInterval = Duration(seconds: 10);

/// Uses one pinned client for REST and for the WebSocket upgrade.
class PinnedHostTransport implements HostTransport {
  PinnedHostTransport(this._credential)
    : _http = PinnedHttpClient(_credential.baseUrl, _credential.pin);

  final HostCredential _credential;
  final PinnedHttpClient _http;

  @override
  Future<Map<String, Object?>> getJson(String path) async =>
      PinnedHttpClient.decodeObject(await getBytes(path));

  @override
  Future<Uint8List> getBytes(String path) =>
      _http.send('GET', path, token: _credential.accessToken);

  @override
  Future<HostSocket> connect() => PinnedHttpClient.guard(() async {
    final socket = await WebSocket.connect(
      _credential.baseUrl.replace(scheme: 'wss', path: '/api/v1/ws').toString(),
      headers: {
        HttpHeaders.authorizationHeader: 'Bearer ${_credential.accessToken}',
      },
      customClient: _http.client,
    );
    socket.pingInterval = _pingInterval;
    return _IoHostSocket(socket);
  });

  @override
  void close() => _http.close();
}

class _IoHostSocket implements HostSocket {
  _IoHostSocket(this._socket);

  final WebSocket _socket;

  @override
  Stream<String> get messages => _socket
      .where((message) => message is String)
      .cast<String>()
      .handleError((Object _) {});

  @override
  int? get closeCode => _socket.closeCode;

  @override
  void send(String message) => _socket.add(message);

  @override
  void close() => unawaited(_socket.close());
}
