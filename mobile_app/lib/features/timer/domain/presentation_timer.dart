import '../../session/domain/session_state.dart';

/// Timer reading for one moment, derived from host time and never stored.
class TimerReading {
  const TimerReading({
    required this.elapsed,
    required this.sinceAttachment,
    this.remaining,
  });

  final Duration elapsed;

  /// The show was already running when the computer noticed it.
  final bool sinceAttachment;

  /// Countdown left, negative in overtime; null when the countdown is off.
  final Duration? remaining;

  bool get isOvertime => remaining?.isNegative ?? false;
}

/// Uses the host's own clock for the time up to the snapshot and the phone's monotonic clock after
/// it, so a wrong phone clock has no effect. Returns null when no show runs.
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
  final elapsed = state.serverTime.difference(startedAt) + (now - receivedAt);
  final shown = elapsed.isNegative ? Duration.zero : elapsed;
  return TimerReading(
    elapsed: shown,
    sinceAttachment: state.timerAnchor == TimerAnchor.attachedToExistingShow,
    remaining: countdownMinutes == null
        ? null
        : Duration(minutes: countdownMinutes) - shown,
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
