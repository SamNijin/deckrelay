import 'dart:convert';

import '../../../core/security/certificate_pin.dart';
import '../../../core/security/private_host_url.dart';

/// Why pairing input was refused. [message] tells the user what to do.
class PairingInputException implements Exception {
  const PairingInputException(this.message);

  final String message;

  @override
  String toString() => message;
}

/// Everything needed to pair once. Never persisted.
class PairingPayload {
  const PairingPayload._({
    required this.baseUrl,
    required this.hostName,
    required this.pin,
    required this.secret,
  });

  /// Reads the QR code shown by the companion.
  factory PairingPayload.parseQr(
    String text, {
    required DateTime now,
    bool allowLoopback = false,
  }) {
    const invalid = PairingInputException('This is not a DeckRelay code.');
    final Object? decoded;
    try {
      decoded = jsonDecode(text);
    } on FormatException {
      throw invalid;
    }
    if (decoded is! Map<String, Object?>) {
      throw invalid;
    }
    if (decoded case {'protocolVersion': final int version} when version != 1) {
      throw const PairingInputException(
        'The computer uses a different DeckRelay version. Update both apps.',
      );
    }
    if (decoded case {
      'protocolVersion': 1,
      'baseUrl': final String baseUrl,
      'hostName': final String hostName,
      'certSha256': final String fingerprint,
      'pairingSecret': final String secret,
      'expiresAt': final String expiry,
    }) {
      final expiresAt = DateTime.tryParse(expiry);
      if (expiresAt == null || !expiresAt.isUtc) {
        throw invalid;
      }
      final payload = PairingPayload._validated(
        baseUrl,
        hostName,
        fingerprint,
        secret,
        allowLoopback: allowLoopback,
      );
      if (!now.isBefore(expiresAt)) {
        throw const PairingInputException(
          'This code has expired. Create a new one on the computer. If it '
          'keeps happening, check the clock on both devices.',
        );
      }
      return payload;
    }
    throw invalid;
  }

  /// Builds a payload from details typed by the user. The host still enforces the code's expiry.
  factory PairingPayload.manual({
    required String address,
    required String fingerprint,
    required String code,
    bool allowLoopback = false,
  }) => PairingPayload._validated(
    address,
    'Computer',
    fingerprint,
    code.trim(),
    allowLoopback: allowLoopback,
  );

  factory PairingPayload._validated(
    String address,
    String hostName,
    String fingerprint,
    String secret, {
    required bool allowLoopback,
  }) {
    final baseUrl = parsePrivateHostUrl(address, allowLoopback: allowLoopback);
    if (baseUrl == null) {
      throw const PairingInputException(
        'The address must be a private network address such as '
        'https://192.168.1.10:8765.',
      );
    }
    final pin = CertificatePin.tryParse(fingerprint);
    if (pin == null) {
      throw const PairingInputException(
        'The fingerprint must have 64 hexadecimal digits.',
      );
    }
    if (secret.isEmpty || secret.length > 256) {
      throw const PairingInputException('Enter the code from the computer.');
    }
    if (hostName.isEmpty || hostName.length > 128) {
      throw const PairingInputException('This is not a DeckRelay code.');
    }
    return PairingPayload._(
      baseUrl: baseUrl,
      hostName: hostName,
      pin: pin,
      secret: secret,
    );
  }

  final Uri baseUrl;
  final String hostName;
  final CertificatePin pin;
  final String secret;
}
