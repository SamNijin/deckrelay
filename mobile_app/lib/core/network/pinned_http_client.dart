import 'dart:async';
import 'dart:convert';
import 'dart:io';
import 'dart:typed_data';

import '../security/certificate_pin.dart';
import 'host_failure.dart';

const _connectTimeout = Duration(seconds: 5);
const _requestTimeout = Duration(seconds: 20);
const _maxResponseBytes = 16 * 1024 * 1024;

/// HTTPS to one host that is trusted only through its certificate fingerprint.
///
/// No system or user root is trusted, so the pin check sees every certificate, including ones a
/// public authority signed. Proxies and redirects are off because both could change the peer.
class PinnedHttpClient {
  PinnedHttpClient(this.baseUrl, CertificatePin pin)
    : client = HttpClient(context: SecurityContext(withTrustedRoots: false)) {
    client
      ..connectionTimeout = _connectTimeout
      ..findProxy = ((_) => 'DIRECT')
      ..userAgent = null
      ..badCertificateCallback = (certificate, host, port) =>
          pin.matches(certificate.der);
  }

  final Uri baseUrl;
  final HttpClient client;

  Future<Uint8List> send(
    String method,
    String path, {
    String? token,
    Map<String, Object?>? body,
  }) => guard(() async {
    final request = await client.openUrl(method, baseUrl.resolve(path));
    request.followRedirects = false;
    if (token != null) {
      request.headers.set(HttpHeaders.authorizationHeader, 'Bearer $token');
    }
    if (body != null) {
      request.headers.contentType = ContentType.json;
      request.write(jsonEncode(body));
    }
    final response = await request.close();
    final bytes = await _read(response);
    if (response.statusCode != HttpStatus.ok) {
      throw _failure(response.statusCode, bytes);
    }
    return bytes;
  });

  void close() => client.close(force: true);

  static Map<String, Object?> decodeObject(List<int> bytes) {
    try {
      if (jsonDecode(utf8.decode(bytes)) case final Map<String, Object?> map) {
        return map;
      }
    } on FormatException {
      // Reported below.
    }
    throw const HostFailure(
      HostFailureKind.invalidResponse,
      'The computer sent an unreadable answer.',
    );
  }

  /// Translates platform networking errors into [HostFailure].
  static Future<T> guard<T>(Future<T> Function() action) async {
    try {
      return await action().timeout(_requestTimeout);
    } on HandshakeException {
      throw const HostFailure(
        HostFailureKind.pinMismatch,
        'The computer could not prove its identity.',
      );
    } on WebSocketException catch (error) {
      throw error.httpStatusCode == HttpStatus.unauthorized
          ? _unauthorized
          : _unreachable;
    } on IOException {
      throw _unreachable;
    } on TimeoutException {
      throw _unreachable;
    }
  }

  static const _unauthorized = HostFailure(
    HostFailureKind.unauthorized,
    'Access has ended. Pair this phone again.',
  );

  static const _unreachable = HostFailure(
    HostFailureKind.unreachable,
    'The computer cannot be reached. Check that both devices use the same '
    'Wi-Fi and that the connection is started.',
  );

  static Future<Uint8List> _read(HttpClientResponse response) async {
    final builder = BytesBuilder(copy: false);
    await for (final chunk in response) {
      builder.add(chunk);
      if (builder.length > _maxResponseBytes) {
        throw const HostFailure(
          HostFailureKind.invalidResponse,
          'The computer sent too much data.',
        );
      }
    }
    return builder.takeBytes();
  }

  static HostFailure _failure(int status, Uint8List bytes) {
    String? code;
    try {
      if (decodeObject(bytes)['error'] case {'code': final String value}) {
        code = value;
      }
    } on HostFailure {
      // The status alone decides.
    }
    return switch ((status, code)) {
      (HttpStatus.unauthorized, _) => _unauthorized,
      // Sent by hosts before V1.1, which pair a single phone.
      (HttpStatus.conflict, 'already_paired') => const HostFailure(
        HostFailureKind.alreadyPaired,
        'Another phone is paired. Revoke it on the computer first.',
      ),
      (HttpStatus.conflict, 'device_limit') => const HostFailure(
        HostFailureKind.deviceLimit,
        'Too many devices are paired. Revoke one on the computer first.',
      ),
      (HttpStatus.tooManyRequests, _) => const HostFailure(
        HostFailureKind.throttled,
        'Too many attempts. Wait a minute and try again.',
      ),
      (HttpStatus.conflict || HttpStatus.notFound, _) => const HostFailure(
        HostFailureKind.stale,
        'The slideshow has changed.',
      ),
      (HttpStatus.serviceUnavailable, _) => const HostFailure(
        HostFailureKind.unavailable,
        'PowerPoint is busy. Try again.',
      ),
      _ => const HostFailure(
        HostFailureKind.invalidResponse,
        'The computer rejected the request.',
      ),
    };
  }
}
