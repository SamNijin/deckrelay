import '../../../core/security/host_credential.dart';
import 'pairing_payload.dart';

/// Exchanges a single-use secret for a credential. Throws `HostFailure`.
abstract interface class PairingClient {
  Future<HostCredential> pair(PairingPayload payload);
}
