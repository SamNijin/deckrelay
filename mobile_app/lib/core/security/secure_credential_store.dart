import 'dart:convert';

import 'package:flutter/services.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

import 'certificate_pin.dart';
import 'host_credential.dart';

/// Stores the credential as one entry, so it can never be half written.
class SecureCredentialStore implements CredentialStore {
  const SecureCredentialStore();

  static const _key = 'paired_host_v1';
  static const _storage = FlutterSecureStorage();

  @override
  Future<HostCredential?> read() async {
    try {
      final text = await _storage.read(key: _key);
      if (text == null) {
        return null;
      }
      final values = jsonDecode(text) as Map<String, Object?>;
      return HostCredential(
        baseUrl: Uri.parse(values['baseUrl']! as String),
        hostName: values['hostName']! as String,
        pin: CertificatePin.tryParse(values['certSha256']! as String)!,
        accessToken: values['accessToken']! as String,
        expiresAt: DateTime.parse(values['expiresAt']! as String),
      );
    } on PlatformException {
      return null;
    } on FormatException {
      return null;
    } on TypeError {
      // An entry from another version is worthless; pairing again replaces it.
      return null;
    }
  }

  @override
  Future<void> write(HostCredential credential) => _storage.write(
    key: _key,
    value: jsonEncode({
      'baseUrl': credential.baseUrl.toString(),
      'hostName': credential.hostName,
      'certSha256': credential.pin.hex,
      'accessToken': credential.accessToken,
      'expiresAt': credential.expiresAt.toIso8601String(),
    }),
  );

  @override
  Future<void> clear() => _storage.delete(key: _key);
}
