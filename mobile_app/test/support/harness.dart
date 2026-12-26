import 'package:deckrelay/app/composition/ports.dart';
import 'package:deckrelay/core/network/backoff.dart';
import 'package:deckrelay/core/platform/monotonic_clock.dart';
import 'package:deckrelay/core/platform/screen_awake.dart';
import 'package:deckrelay/core/security/certificate_pin.dart';
import 'package:deckrelay/core/security/host_credential.dart';
import 'package:deckrelay/features/connection/domain/pairing_client.dart';
import 'package:deckrelay/features/connection/domain/pairing_payload.dart';
import 'package:deckrelay/features/settings/domain/settings.dart';
import 'package:flutter_riverpod/misc.dart';

import 'fake_host.dart';

final now = DateTime.utc(2026, 1, 1, 10);

final credential = HostCredential(
  baseUrl: Uri.parse('https://192.168.1.10:8765'),
  hostName: '[MOCK] Test host',
  pin: CertificatePin.tryParse('ab' * 32)!,
  accessToken: 'synthetic-token',
  expiresAt: now.add(const Duration(hours: 8)),
);

class MemoryCredentialStore implements CredentialStore {
  MemoryCredentialStore([this.value]);

  HostCredential? value;

  @override
  Future<HostCredential?> read() async => value;

  @override
  Future<void> write(HostCredential credential) async => value = credential;

  @override
  Future<void> clear() async => value = null;
}

class MemorySettingsStore implements SettingsStore {
  MemorySettingsStore([this.value = const Settings()]);

  Settings value;

  @override
  Settings load() => value;

  @override
  Future<void> save(Settings settings) async => value = settings;
}

class FakeScreenAwake implements ScreenAwake {
  bool enabled = false;

  @override
  Future<void> set({required bool enabled}) async => this.enabled = enabled;
}

class ManualClock implements MonotonicClock {
  Duration value = Duration.zero;

  @override
  Duration now() => value;
}

class ShortBackoff extends Backoff {
  @override
  Duration delay(int attempt) => const Duration(milliseconds: 10);
}

class FakePairingClient implements PairingClient {
  Future<HostCredential> Function(PairingPayload) answer = (_) async =>
      credential;

  @override
  Future<HostCredential> pair(PairingPayload payload) => answer(payload);
}

/// Replaces every port with an in-memory version.
class Harness {
  Harness({
    FakeHost? host,
    bool paired = true,
    Settings settings = const Settings(),
  }) : host = host ?? FakeHost(),
       credentials = MemoryCredentialStore(paired ? credential : null),
       settings = MemorySettingsStore(settings);

  final FakeHost host;
  final MemoryCredentialStore credentials;
  final MemorySettingsStore settings;
  final FakeScreenAwake screen = FakeScreenAwake();
  final ManualClock clock = ManualClock();
  final FakePairingClient pairing = FakePairingClient();

  List<Override> get overrides => [
    credentialStoreProvider.overrideWithValue(credentials),
    settingsStoreProvider.overrideWithValue(settings),
    pairingClientProvider.overrideWithValue(pairing),
    transportFactoryProvider.overrideWithValue((_) => host),
    monotonicClockProvider.overrideWithValue(clock),
    wallClockProvider.overrideWithValue(() => now),
    backoffProvider.overrideWithValue(ShortBackoff()),
    screenAwakeProvider.overrideWithValue(screen),
    allowLoopbackHostProvider.overrideWithValue(false),
  ];
}
