import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/composition/ports.dart';
import '../../session/application/session_controller.dart';

/// Shortest time between two moves, below the host's limit of 60 per second.
const pointerInterval = Duration(milliseconds: 33);

/// A resting finger repeats its place, because the host hides a pointer that falls silent.
const pointerRepeat = Duration(milliseconds: 500);

final pointerProvider = NotifierProvider.autoDispose<PointerController, bool>(
  PointerController.new,
);

/// Sends the finger's place while it touches the slide. True while pointing.
///
/// Any change of slide, role, link or blackout ends it. The finger must then touch again, so the
/// pointer never jumps onto a slide the presenter did not aim at.
class PointerController extends Notifier<bool> {
  Timer? _timer;
  String? _slideId;
  ({double x, double y})? _latest;
  Duration? _sentAt;

  @override
  bool build() {
    ref
      ..listen(
        sessionProvider.select(
          (view) => view.canPoint ? view.state!.currentSlideId : null,
        ),
        (_, slideId) {
          if (state && slideId != _slideId) {
            stop();
          }
        },
      )
      ..onDispose(() => _timer?.cancel());
    return false;
  }

  /// Starts pointing at a place given as shares of the slide's width and height.
  void start(double x, double y) {
    final view = ref.read(sessionProvider);
    if (!view.canPoint || !_isOnSlide(x, y)) {
      return;
    }
    _slideId = view.state!.currentSlideId;
    state = true;
    _latest = (x: x, y: y);
    _send();
  }

  /// Leaving the slide ends the pointer instead of pinning it to the edge.
  void move(double x, double y) {
    if (!state) {
      return;
    }
    if (!_isOnSlide(x, y)) {
      stop();
      return;
    }
    _latest = (x: x, y: y);
    final wait = pointerInterval - (_now() - _sentAt!);
    if (wait <= Duration.zero) {
      _send();
    } else {
      _schedule(wait);
    }
  }

  void stop() {
    if (!state) {
      return;
    }
    _timer?.cancel();
    state = false;
    ref.read(sessionProvider.notifier).stopPointer();
  }

  void _send() {
    final place = _latest!;
    _sentAt = _now();
    ref
        .read(sessionProvider.notifier)
        .movePointer(slideId: _slideId!, x: place.x, y: place.y);
    _schedule(pointerRepeat);
  }

  void _schedule(Duration delay) {
    _timer?.cancel();
    _timer = Timer(delay, _send);
  }

  Duration _now() => ref.read(monotonicClockProvider).now();

  static bool _isOnSlide(double x, double y) =>
      x >= 0 && x <= 1 && y >= 0 && y <= 1;
}
