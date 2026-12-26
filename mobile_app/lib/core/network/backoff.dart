import 'dart:math';

/// Reconnect delays of 0.5, 1, 2, 4 and then 8 seconds, each with up to 25% jitter, at most 10 s.
class Backoff {
  Backoff([Random? random]) : _random = random ?? Random();

  static const _steps = [500, 1000, 2000, 4000, 8000];
  static const _cap = 10000;

  final Random _random;

  Duration delay(int attempt) {
    final base = _steps[min(attempt, _steps.length - 1)];
    final jitter = 0.75 + _random.nextDouble() / 2;
    return Duration(milliseconds: min((base * jitter).round(), _cap));
  }
}
