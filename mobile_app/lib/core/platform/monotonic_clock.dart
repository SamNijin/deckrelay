/// Time that never jumps when the wall clock is corrected. It may pause while the device sleeps, so
/// timers resynchronize with the host on resume.
class MonotonicClock {
  final Stopwatch _stopwatch = Stopwatch()..start();

  Duration now() => _stopwatch.elapsed;
}
