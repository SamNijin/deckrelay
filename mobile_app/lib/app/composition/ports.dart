import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/network/backoff.dart';
import '../../core/network/host_transport.dart';
import '../../core/network/pinned_host_transport.dart';
import '../../core/platform/monotonic_clock.dart';
import '../../core/platform/screen_awake.dart';
import '../../core/security/host_credential.dart';
import '../../core/security/secure_credential_store.dart';
import '../../features/connection/data/pinned_pairing_client.dart';
import '../../features/connection/domain/pairing_client.dart';
import '../../features/settings/domain/settings.dart';

/// Ports to the platform and the network. Tests override these and nothing else.

final credentialStoreProvider = Provider<CredentialStore>(
  (ref) => const SecureCredentialStore(),
);

final pairingClientProvider = Provider<PairingClient>(
  (ref) => const PinnedPairingClient(),
);

final transportFactoryProvider =
    Provider<HostTransport Function(HostCredential)>(
      (ref) => PinnedHostTransport.new,
    );

final monotonicClockProvider = Provider<MonotonicClock>(
  (ref) => MonotonicClock(),
);

final wallClockProvider = Provider<DateTime Function()>(
  (ref) =>
      () => DateTime.now().toUtc(),
);

final backoffProvider = Provider<Backoff>((ref) => Backoff());

final screenAwakeProvider = Provider<ScreenAwake>(
  (ref) => const WakelockScreenAwake(),
);

/// Overridden in `main` once preferences are loaded.
final settingsStoreProvider = Provider<SettingsStore>(
  (ref) => throw UnimplementedError('settingsStoreProvider'),
);

/// The development host may listen on loopback; release builds never accept that.
final allowLoopbackHostProvider = Provider<bool>((ref) => !kReleaseMode);
