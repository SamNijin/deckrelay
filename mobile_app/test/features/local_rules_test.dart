import 'dart:typed_data';

import 'package:deckrelay/features/preview/domain/preview_cache.dart';
import 'package:deckrelay/features/session/domain/session_state.dart';
import 'package:deckrelay/features/settings/data/preferences_settings_store.dart';
import 'package:deckrelay/features/settings/domain/settings.dart';
import 'package:deckrelay/features/timer/domain/presentation_timer.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

SessionState _state({
  Duration elapsed = const Duration(minutes: 10),
  TimerAnchor anchor = TimerAnchor.showBegin,
}) => SessionState(
  revision: 1,
  status: SessionStatus.presenting,
  sessionId: 's',
  currentSlideId: 'slide-1',
  startedAt: DateTime.utc(2026),
  serverTime: DateTime.utc(2026).add(elapsed),
  timerAnchor: anchor,
);

void main() {
  group('TC-F-009-01 timer', () {
    test('adds monotonic time to the host snapshot', () {
      final reading = readTimer(
        state: _state(),
        receivedAt: const Duration(seconds: 100),
        now: const Duration(seconds: 130),
        countdownMinutes: 30,
      )!;
      expect(reading.elapsed, const Duration(minutes: 10, seconds: 30));
      expect(reading.remaining, const Duration(minutes: 19, seconds: 30));
      expect((reading.isOvertime, reading.sinceAttachment), (false, false));
    });

    test('reports overtime and late attachment', () {
      final reading = readTimer(
        state: _state(anchor: TimerAnchor.attachedToExistingShow),
        receivedAt: Duration.zero,
        now: Duration.zero,
        countdownMinutes: 9,
      )!;
      expect(reading.remaining, const Duration(minutes: -1));
      expect((reading.isOvertime, reading.sinceAttachment), (true, true));
    });

    test('a new snapshot after reconnect corrects drift', () {
      final reading = readTimer(
        state: _state(elapsed: const Duration(minutes: 20)),
        receivedAt: const Duration(seconds: 500),
        now: const Duration(seconds: 500),
      )!;
      expect(reading.elapsed, const Duration(minutes: 20));
    });

    test('is inactive without a show', () {
      final waiting = SessionState(
        revision: 1,
        status: SessionStatus.waiting,
        serverTime: DateTime.utc(2026),
      );
      expect(
        readTimer(
          state: waiting,
          receivedAt: Duration.zero,
          now: Duration.zero,
        ),
        isNull,
      );
    });

    test('formats durations', () {
      expect(formatDuration(const Duration(seconds: 65)), '1:05');
      expect(formatDuration(const Duration(seconds: -5)), '0:05');
      expect(formatDuration(const Duration(hours: 1, seconds: 9)), '1:00:09');
    });
  });

  test('TC-F-005-01 preview cache evicts by use, size and deck', () {
    final cache = PreviewCache(maxBytes: 20);
    PreviewKey key(int slide, [int revision = 1]) =>
        (sessionId: 's', deckRevision: revision, slideId: 'slide-$slide');
    cache[key(1)] = Uint8List(10);
    cache[key(2)] = Uint8List(10);
    expect(cache[key(1)], isNotNull);
    cache[key(3)] = Uint8List(10);
    expect(cache[key(2)], isNull);
    expect(cache[key(1)], isNotNull);
    expect(cache[key(1, 2)], isNull);
    cache.retainOnly('s', 2);
    expect(cache.length, 0);
  });

  test('settings survive a restart and ignore damaged values', () async {
    SharedPreferences.setMockInitialValues({'countdown_minutes': -4});
    final store = PreferencesSettingsStore(
      await SharedPreferences.getInstance(),
    );
    expect(store.load().countdownMinutes, isNull);
    await store.save(
      const Settings(
        mode: PresentationMode.teleprompter,
        countdownMinutes: 45,
        notesFontSize: 30,
      ),
    );
    final loaded = store.load();
    expect(
      (loaded.mode, loaded.countdownMinutes, loaded.notesFontSize),
      (PresentationMode.teleprompter, 45, 30.0),
    );
  });
}
