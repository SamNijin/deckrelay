import 'dart:convert';

import 'package:deckrelay/core/network/backoff.dart';
import 'package:deckrelay/core/security/certificate_pin.dart';
import 'package:deckrelay/core/security/private_host_url.dart';
import 'package:deckrelay/features/connection/domain/pairing_payload.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/protocol_fixtures.dart';

void main() {
  final valid = fixture('qrPayload');
  final beforeExpiry = DateTime.utc(2026, 12, 25, 10, 1);

  PairingPayload parse(Map<String, Object?> changes, {DateTime? now}) =>
      PairingPayload.parseQr(
        jsonEncode({...valid, ...changes}),
        now: now ?? beforeExpiry,
      );

  test('TC-F-003-01 accepts the protocol fixture', () {
    final payload = parse({});
    expect(payload.baseUrl.toString(), 'https://192.168.1.10:8765');
    expect(payload.pin.hex, valid['certSha256']);
  });

  for (final (name, changes) in [
    ('plaintext', {'baseUrl': 'http://192.168.1.10:8765'}),
    ('public address', {'baseUrl': 'https://8.8.8.8:8765'}),
    ('loopback', {'baseUrl': 'https://127.0.0.1:8765'}),
    ('host name', {'baseUrl': 'https://example.com:8765'}),
    ('missing port', {'baseUrl': 'https://192.168.1.10'}),
    ('path', {'baseUrl': 'https://192.168.1.10:8765/x'}),
    ('user info', {'baseUrl': 'https://a@192.168.1.10:8765'}),
    ('short fingerprint', {'certSha256': 'abcd'}),
    ('empty secret', {'pairingSecret': ''}),
    ('missing secret', {'pairingSecret': null}),
    ('local-time expiry', {'expiresAt': '2026-12-25T10:02:00'}),
    ('other version', {'protocolVersion': 2}),
  ]) {
    test('TC-F-003-01 rejects $name', () {
      expect(() => parse(changes), throwsA(isA<PairingInputException>()));
    });
  }

  test('TC-F-003-01 rejects an expired code and other QR codes', () {
    expect(
      () => parse({}, now: DateTime.utc(2026, 12, 25, 10, 2)),
      throwsA(
        isA<PairingInputException>().having(
          (error) => error.message,
          'message',
          contains('expired'),
        ),
      ),
    );
    for (final text in ['', 'https://example.com', '[1]', 'null']) {
      expect(
        () => PairingPayload.parseQr(text, now: beforeExpiry),
        throwsA(isA<PairingInputException>()),
      );
    }
  });

  test('TC-F-003-01 pin matches only the exact certificate', () {
    // SHA-256 of "abc", from FIPS 180-2.
    final pin = CertificatePin.tryParse(
      'BA:78:16:BF 8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD',
    )!;
    expect(pin.matches(utf8.encode('abc')), isTrue);
    expect(pin.matches(utf8.encode('abd')), isFalse);
  });

  test('loopback is accepted only when allowed', () {
    expect(
      parsePrivateHostUrl('https://127.0.0.1:8765', allowLoopback: true),
      isNotNull,
    );
  });

  test('TC-F-011-01 backoff grows, jitters and stays within 10 seconds', () {
    final backoff = Backoff();
    for (final (attempt, base) in [500, 1000, 2000, 4000, 8000, 8000].indexed) {
      for (var sample = 0; sample < 50; sample++) {
        final delay = backoff.delay(attempt).inMilliseconds;
        expect(delay, inInclusiveRange(base * 0.75, base * 1.25));
        expect(delay, lessThanOrEqualTo(10000));
      }
    }
  });
}
