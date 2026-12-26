import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/composition/ports.dart';
import '../../session/application/session_controller.dart';
import '../../settings/application/settings_controller.dart';
import '../domain/presentation_timer.dart';

/// Current reading, recomputed every second only while something displays it.
final timerProvider = Provider.autoDispose<TimerReading?>((ref) {
  final (state, receivedAt) = ref.watch(
    sessionProvider.select((view) => (view.state, view.receivedAt)),
  );
  final reading = readTimer(
    state: state,
    receivedAt: receivedAt,
    now: ref.watch(monotonicClockProvider).now(),
    countdownMinutes: ref.watch(
      settingsProvider.select((settings) => settings.countdownMinutes),
    ),
  );
  if (reading != null) {
    final tick = Timer(const Duration(seconds: 1), ref.invalidateSelf);
    ref.onDispose(tick.cancel);
  }
  return reading;
});
