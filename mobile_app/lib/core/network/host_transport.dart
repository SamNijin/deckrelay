import 'dart:typed_data';

/// Authenticated exchange with one paired host. Every method throws only `HostFailure`.
abstract interface class HostTransport {
  Future<Map<String, Object?>> getJson(String path);

  Future<Uint8List> getBytes(String path);

  Future<HostSocket> connect();

  void close();
}

abstract interface class HostSocket {
  /// Text messages in arrival order. Ends without an error when the connection closes.
  Stream<String> get messages;

  /// Available after [messages] ends; null when the connection was lost without a close.
  int? get closeCode;

  void send(String message);

  void close();
}
