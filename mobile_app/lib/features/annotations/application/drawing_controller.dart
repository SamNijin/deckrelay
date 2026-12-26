import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../session/application/session_controller.dart';
import '../../session/domain/session_view.dart';
import '../domain/stroke.dart';

/// What this phone drew on the current slide.
class DrawingView {
  const DrawingView({
    this.confirmed = const [],
    this.waiting = const [],
    this.current,
  });

  /// The audience sees these.
  final List<Stroke> confirmed;

  /// Finished here, but not confirmed by the computer.
  final List<Stroke> waiting;

  /// Under the finger now.
  final Stroke? current;
}

final drawingProvider = NotifierProvider<DrawingController, DrawingView>(
  DrawingController.new,
);

/// Collects strokes and sends them one after the other, because only one command may be pending.
/// Nothing is stored; a change of slide, role or link drops everything.
class DrawingController extends Notifier<DrawingView> {
  bool _sending = false;

  @override
  DrawingView build() {
    ref
      ..listen(
        sessionProvider.select(
          (view) => (
            view.isLive,
            view.state?.sessionId,
            view.state?.currentSlideId,
            view.state?.isViewer,
          ),
        ),
        (_, _) => state = const DrawingView(),
      )
      ..listen(sessionProvider.select((view) => view.state?.drawingCount), (
        _,
        count,
      ) {
        // The computer removed them, for example after a lost connection.
        if (count == 0 && state.confirmed.isNotEmpty) {
          state = DrawingView(waiting: state.waiting, current: state.current);
        }
      })
      ..listen(sessionProvider.select((view) => view.pending == null), (
        _,
        idle,
      ) {
        if (idle) {
          unawaited(_sendNext());
        }
      });
    return const DrawingView();
  }

  void start(double x, double y, StrokeColor color, StrokeWidth width) {
    if (ref.read(sessionProvider).mayDraw) {
      _set(
        current: Stroke(
          color: color,
          width: width,
          places: [(x: x.clamp(0, 1), y: y.clamp(0, 1))],
        ),
      );
    }
  }

  void move(double x, double y) {
    if (state.current case final current?) {
      _set(current: current.extendedTo(x, y));
    }
  }

  void end() {
    if (state.current case final current?) {
      _set(waiting: [...state.waiting, current]);
      unawaited(_sendNext());
    }
  }

  Future<void> undo() async {
    if (await _session.send(PresenterAction.undoDrawing) &&
        state.confirmed.isNotEmpty) {
      _set(
        confirmed: state.confirmed.sublist(0, state.confirmed.length - 1),
        current: state.current,
      );
    }
  }

  Future<void> clear() => _session.send(PresenterAction.clearDrawings);

  SessionController get _session => ref.read(sessionProvider.notifier);

  Future<void> _sendNext() async {
    if (_sending ||
        state.waiting.isEmpty ||
        !ref.read(sessionProvider).canDraw) {
      return;
    }
    final stroke = state.waiting.first;
    _sending = true;
    final accepted = await _session.send(PresenterAction.draw, stroke: stroke);
    _sending = false;
    // After a change of slide the stroke is no longer here and must not come back.
    if (!ref.mounted || !state.waiting.contains(stroke)) {
      return;
    }
    _set(
      confirmed: accepted ? [...state.confirmed, stroke] : null,
      waiting: [...state.waiting]..remove(stroke),
      current: state.current,
    );
    unawaited(_sendNext());
  }

  void _set({List<Stroke>? confirmed, List<Stroke>? waiting, Stroke? current}) {
    state = DrawingView(
      confirmed: confirmed ?? state.confirmed,
      waiting: waiting ?? state.waiting,
      current: current,
    );
  }
}
