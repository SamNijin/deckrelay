import 'session_state.dart';

enum LinkStatus {
  connecting,
  live,
  reconnecting,

  /// Another connection from this phone took over; reconnecting would start a fight.
  replaced,
}

enum PresenterAction {
  next,
  previous,
  gotoSlide,
  blackout,
  resume,
  timerSet,
  timerPause,
  timerResume,
  timerReset,
  draw,
  undoDrawing,
  clearDrawings,
}

class PendingCommand {
  const PendingCommand(this.requestId, {this.ack});

  final String requestId;
  final CommandAck? ack;
}

/// What all screens share: confirmed state, link health and the one command in flight.
class SessionView {
  const SessionView({
    this.link = LinkStatus.connecting,
    this.state,
    this.receivedAt = Duration.zero,
    this.pending,
    this.notice,
  });

  final LinkStatus link;

  /// Last confirmed state; stale unless [isLive].
  final SessionState? state;

  /// Monotonic time at which [state] arrived.
  final Duration receivedAt;
  final PendingCommand? pending;

  /// One-time message about the last command.
  final String? notice;

  bool get isLive => link == LinkStatus.live;

  bool get _canCommand =>
      isLive &&
      pending == null &&
      state != null &&
      state!.isPresenting &&
      !state!.isViewer;

  /// The slide cannot be changed while the audience sees a black screen.
  bool get canNavigate =>
      _canCommand && state!.capabilities.navigate && !state!.blackedOut;

  bool get canSetBlackout => _canCommand && state!.capabilities.blackout;

  /// Pointing is independent of a command in flight.
  bool get canPoint =>
      isLive &&
      state != null &&
      state!.isPresenting &&
      state!.capabilities.laserPointer &&
      !state!.isViewer &&
      !state!.blackedOut;

  /// A stroke may start even while the one before it is still being confirmed.
  bool get mayDraw =>
      isLive &&
      state != null &&
      state!.isPresenting &&
      state!.capabilities.drawing &&
      !state!.isViewer &&
      !state!.blackedOut;

  bool get canDraw => mayDraw && pending == null;

  bool get canChangeTimer => _canCommand && state!.capabilities.sharedTimer;

  bool get canAskForControl =>
      isLive && state != null && state!.isViewer && !state!.controlRequested;

  bool get canGoNext => canNavigate && state!.nextSlideId != null;

  bool get canGoPrevious => canNavigate && state!.previousSlideId != null;
}
