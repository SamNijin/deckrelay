import 'certificate_pin.dart';

/// Access to one paired host. Kept only in platform secure storage.
class HostCredential {
  const HostCredential({
    required this.baseUrl,
    required this.hostName,
    required this.pin,
    required this.accessToken,
    required this.expiresAt,
  });

  final Uri baseUrl;
  final String hostName;
  final CertificatePin pin;
  final String accessToken;
  final DateTime expiresAt;
}

abstract interface class CredentialStore {
  Future<HostCredential?> read();

  Future<void> write(HostCredential credential);

  Future<void> clear();
}
