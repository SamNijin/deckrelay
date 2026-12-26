import 'session_state.dart';

enum LinkStatus {
  connecting,
  live,
  reconnecting,

  /// Another connection from this phone took over; reconnecting would start a fight.
  replaced,
}

enum NavigationAction { next, previous, gotoSlide }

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

  bool get canNavigate =>
      isLive &&
      pending == null &&
      (state?.isPresenting ?? false) &&
      state!.capabilities.navigate;

  bool get canGoNext => canNavigate && state!.nextSlideId != null;

  bool get canGoPrevious => canNavigate && state!.previousSlideId != null;
}
