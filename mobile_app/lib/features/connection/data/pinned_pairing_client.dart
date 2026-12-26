import '../../../core/network/host_failure.dart';
import '../../../core/network/pinned_http_client.dart';
import '../../../core/security/host_credential.dart';
import '../domain/pairing_client.dart';
import '../domain/pairing_payload.dart';

class PinnedPairingClient implements PairingClient {
  const PinnedPairingClient();

  /// Shown on the computer. Deliberately generic: no device or owner name leaves the phone.
  static const _clientName = 'Android phone';

  @override
  Future<HostCredential> pair(PairingPayload payload) async {
    final http = PinnedHttpClient(payload.baseUrl, payload.pin);
    try {
      final response = PinnedHttpClient.decodeObject(
        await http.send(
          'POST',
          '/api/v1/pair',
          body: {
            'protocolVersion': 1,
            'pairingSecret': payload.secret,
            'clientName': _clientName,
          },
        ),
      );
      if (response case {
        'protocolVersion': 1,
        'accessToken': final String token,
        'expiresAt': final String expiry,
        'hostName': final String hostName,
      }) {
        final expiresAt = DateTime.tryParse(expiry);
        if (token.isNotEmpty && expiresAt != null) {
          return HostCredential(
            baseUrl: payload.baseUrl,
            hostName: hostName,
            pin: payload.pin,
            accessToken: token,
            expiresAt: expiresAt,
          );
        }
      }
      throw const HostFailure(
        HostFailureKind.invalidResponse,
        'The computer sent an unreadable answer.',
      );
    } on HostFailure catch (failure) {
      // Before pairing there is no access to end, so the general wording would mislead.
      throw failure.kind == HostFailureKind.unauthorized
          ? const HostFailure(
              HostFailureKind.unauthorized,
              'The code is wrong, used or expired. Create a new one on the '
              'computer.',
            )
          : failure;
    } finally {
      http.close();
    }
  }
}
