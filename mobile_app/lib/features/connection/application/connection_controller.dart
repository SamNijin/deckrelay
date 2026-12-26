import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/composition/ports.dart';
import '../../../core/network/host_failure.dart';
import '../../../core/network/host_transport.dart';
import '../../../core/security/host_credential.dart';
import '../domain/pairing_payload.dart';

class PairingState {
  const PairingState({this.credential, this.isPairing = false, this.notice});

  final HostCredential? credential;
  final bool isPairing;

  /// Why pairing failed or access ended.
  final String? notice;
}

final connectionProvider =
    AsyncNotifierProvider<ConnectionController, PairingState>(
      ConnectionController.new,
      retry: (_, _) => null,
    );

/// Transport of the paired host; null when unpaired. Closed as soon as the pairing changes.
final hostTransportProvider = Provider<HostTransport?>((ref) {
  final credential = ref.watch(
    connectionProvider.select((state) => state.value?.credential),
  );
  if (credential == null) {
    return null;
  }
  final transport = ref.watch(transportFactoryProvider)(credential);
  ref.onDispose(transport.close);
  return transport;
});

class ConnectionController extends AsyncNotifier<PairingState> {
  @override
  Future<PairingState> build() async {
    final store = ref.watch(credentialStoreProvider);
    final credential = await store.read();
    if (credential != null &&
        !ref.read(wallClockProvider)().isBefore(credential.expiresAt)) {
      await store.clear();
      return const PairingState();
    }
    return PairingState(credential: credential);
  }

  Future<void> pairWithQr(String text) => _pair(
    () => PairingPayload.parseQr(
      text,
      now: ref.read(wallClockProvider)(),
      allowLoopback: ref.read(allowLoopbackHostProvider),
    ),
  );

  Future<void> pairManually({
    required String address,
    required String fingerprint,
    required String code,
  }) => _pair(
    () => PairingPayload.manual(
      address: address,
      fingerprint: fingerprint,
      code: code,
      allowLoopback: ref.read(allowLoopbackHostProvider),
    ),
  );

  /// Forgets the host. With a [notice], explains why the user has to pair again.
  Future<void> disconnect({String? notice}) async {
    state = AsyncData(PairingState(notice: notice));
    await ref.read(credentialStoreProvider).clear();
  }

  Future<void> _pair(PairingPayload Function() read) async {
    if (state.value?.isPairing ?? true) {
      return;
    }
    state = const AsyncData(PairingState(isPairing: true));
    try {
      final credential = await ref.read(pairingClientProvider).pair(read());
      await ref.read(credentialStoreProvider).write(credential);
      state = AsyncData(PairingState(credential: credential));
    } on PairingInputException catch (error) {
      state = AsyncData(PairingState(notice: error.message));
    } on HostFailure catch (failure) {
      state = AsyncData(PairingState(notice: failure.message));
    }
  }
}
