import 'session_state.dart';
import 'session_view.dart';

sealed class SessionEvent {
  const SessionEvent();
}

/// The host sent a full state. [opensLink] marks the first one of a connection, which replaces
/// anything known before, because the host may have restarted and count revisions anew.
class StateReceived extends SessionEvent {
  const StateReceived(this.state, this.at, {this.opensLink = false});

  final SessionState state;
  final Duration at;
  final bool opensLink;
}

class CommandSent extends SessionEvent {
  const CommandSent(this.requestId);

  final String requestId;
}

class AckReceived extends SessionEvent {
  const AckReceived(this.ack);

  final CommandAck ack;
}

class LinkLost extends SessionEvent {
  const LinkLost();
}

class LinkReplaced extends SessionEvent {
  const LinkReplaced();
}

class NoticeShown extends SessionEvent {
  const NoticeShown();
}

const unconfirmedNotice =
    'The computer did not confirm the change. Check the current slide.';

/// The only place that changes a [SessionView].
SessionView reduceSession(SessionView view, SessionEvent event) =>
    switch (event) {
      StateReceived() => _onState(view, event),
      CommandSent(:final requestId) => _with(
        view,
        pending: PendingCommand(requestId),
      ),
      AckReceived(:final ack) =>
        view.pending?.requestId == ack.requestId
            ? _settle(
                _with(view, pending: PendingCommand(ack.requestId, ack: ack)),
              )
            : view,
      LinkLost() => _onLinkEnd(view, LinkStatus.reconnecting),
      LinkReplaced() => _onLinkEnd(view, LinkStatus.replaced),
      NoticeShown() => _with(view, pending: view.pending),
    };

SessionView _onState(SessionView view, StateReceived event) {
  if (!event.opensLink) {
    final known = view.state;
    if (!view.isLive || known == null) {
      return view;
    }
    // An equal revision still carries a newer server time for the timer.
    if (event.state.revision < known.revision) {
      return view;
    }
  }
  return _settle(
    SessionView(
      link: LinkStatus.live,
      state: event.state,
      receivedAt: event.at,
      pending: view.pending,
      notice: view.notice,
    ),
  );
}

/// Ends the pending command once both its answer and the state that answer refers to are here.
SessionView _settle(SessionView view) {
  final ack = view.pending?.ack;
  if (ack == null || view.state!.revision < ack.stateRevision) {
    return view;
  }
  return _with(view, notice: _describe(ack.errorCode));
}

SessionView _onLinkEnd(SessionView view, LinkStatus link) => SessionView(
  link: link,
  state: view.state,
  receivedAt: view.receivedAt,
  notice: view.pending == null ? view.notice : unconfirmedNotice,
);

SessionView _with(
  SessionView view, {
  PendingCommand? pending,
  String? notice,
}) => SessionView(
  link: view.link,
  state: view.state,
  receivedAt: view.receivedAt,
  pending: pending,
  notice: notice,
);

String? _describe(String? errorCode) => switch (errorCode) {
  null => null,
  'stale_revision' ||
  'stale_session' => 'The slideshow changed at the same moment. Try again.',
  'at_boundary' => 'There is no further slide.',
  'invalid_slide' => 'That slide is no longer available.',
  'blacked_out' => 'Show the slide again before changing it.',
  'forbidden' => 'Another device controls the slideshow now.',
  'limit_reached' => 'Remove a drawing before adding another.',
  'busy' => 'PowerPoint is busy. Try again.',
  'no_active_session' => 'The slideshow has ended.',
  'unsupported_session' => 'This slideshow cannot be controlled.',
  _ => unconfirmedNotice,
};
