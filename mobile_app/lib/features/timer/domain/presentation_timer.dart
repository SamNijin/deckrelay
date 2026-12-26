import '../../session/domain/session_state.dart';

/// Timer reading for one moment, derived from host time and never stored.
class TimerReading {
  const TimerReading({
    required this.elapsed,
    required this.sinceAttachment,
    this.paused = false,
    this.remaining,
  });

  final Duration elapsed;

  /// The show was already running when the computer noticed it.
  final bool sinceAttachment;

  /// The presenter paused the timer for everyone.
  final bool paused;

  /// Countdown left, negative in overtime; null when the countdown is off.
  final Duration? remaining;

  bool get isOvertime => remaining?.isNegative ?? false;
}

/// Uses the host's own clock for the time up to the snapshot and the phone's monotonic clock after
/// it, so a wrong phone clock has no effect. The shared timer and its planned length win over the
/// show's start time and the countdown set on this phone. Returns null when no show runs.
TimerReading? readTimer({
  required SessionState? state,
  required Duration receivedAt,
  required Duration now,
  int? countdownMinutes,
}) {
  final startedAt = state?.startedAt;
  if (state == null || !state.isPresenting || startedAt == null) {
    return null;
  }
  final shared = state.sharedTimer;
  final sinceSnapshot = now - receivedAt;
  final elapsed = switch (shared) {
    null => state.serverTime.difference(startedAt) + sinceSnapshot,
    SharedTimer(running: false) => shared.elapsed,
    _ => shared.elapsed + sinceSnapshot,
  };
  final shown = elapsed.isNegative ? Duration.zero : elapsed;
  final minutes = shared?.minutes ?? countdownMinutes;
  return TimerReading(
    elapsed: shown,
    sinceAttachment:
        state.timerAnchor == TimerAnchor.attachedToExistingShow &&
        !(shared?.wasReset ?? false),
    paused: !(shared?.running ?? true),
    remaining: minutes == null ? null : Duration(minutes: minutes) - shown,
  );
}

/// `m:ss`, or `h:mm:ss` from one hour. The sign is left to the caller.
String formatDuration(Duration value) {
  final seconds = value.abs().inSeconds;
  String two(int number) => number.toString().padLeft(2, '0');
  final minutes = seconds ~/ 60 % 60;
  final hours = seconds ~/ 3600;
  return hours > 0
      ? '$hours:${two(minutes)}:${two(seconds % 60)}'
      : '$minutes:${two(seconds % 60)}';
}
