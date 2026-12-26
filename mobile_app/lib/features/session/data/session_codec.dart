import 'dart:convert';

import '../../annotations/domain/stroke.dart';
import '../domain/session_state.dart';
import '../domain/session_view.dart';

sealed class HostMessage {
  const HostMessage();
}

class StateMessage extends HostMessage {
  const StateMessage(this.state);

  final SessionState state;
}

class AckMessage extends HostMessage {
  const AckMessage(this.ack);

  final CommandAck ack;
}

/// Decodes a WebSocket message. Returns null for unknown types, which later hosts may add, and
/// throws [FormatException] for a known type with wrong content.
HostMessage? decodeHostMessage(String text) {
  switch (jsonDecode(text)) {
    case {'type': 'session_state', 'state': final Map<String, Object?> state}:
      return StateMessage(decodeSessionState(state));
    case {
      'type': 'command_ack',
      'requestId': final String requestId,
      'ok': final bool ok,
      'stateRevision': final int stateRevision,
      'error': final Object? error,
    }:
      final code = switch (error) {
        {'code': final String code} => code,
        _ => 'command_failed',
      };
      return AckMessage(
        CommandAck(
          requestId: requestId,
          stateRevision: stateRevision,
          errorCode: ok ? null : code,
        ),
      );
    case {'type': 'session_state' || 'command_ack'}:
      throw const FormatException('Malformed host message.');
    default:
      return null;
  }
}

SessionState decodeSessionState(Map<String, Object?> json) {
  if (json['protocolVersion'] != 1) {
    throw const FormatException('Unsupported protocol version.');
  }
  final status = switch (json['status']) {
    'waiting' => SessionStatus.waiting,
    'presenting' => SessionStatus.presenting,
    'unsupported' => SessionStatus.unsupported,
    'unavailable' => SessionStatus.unavailable,
    _ => throw const FormatException('Unknown session status.'),
  };
  final state = SessionState(
    revision: _required<int>(json, 'revision'),
    status: status,
    serverTime: _time(json, 'serverTime')!,
    sessionId: _optional<String>(json, 'sessionId'),
    deckRevision: _required<int>(json, 'deckRevision'),
    presentationName: _optional<String>(json, 'presentationName'),
    totalVisibleSlides: _required<int>(json, 'totalVisibleSlides'),
    currentSlideId: _optional<String>(json, 'currentSlideId'),
    currentDeckIndex: _optional<int>(json, 'currentDeckIndex'),
    currentOrder: _optional<int>(json, 'currentOrder'),
    previousSlideId: _optional<String>(json, 'previousSlideId'),
    nextSlideId: _optional<String>(json, 'nextSlideId'),
    startedAt: _time(json, 'startedAt'),
    timerAnchor: switch (json['timerAnchor']) {
      'show_begin' => TimerAnchor.showBegin,
      'attached_to_existing_show' => TimerAnchor.attachedToExistingShow,
      _ => null,
    },
    capabilities: _capabilities(json['capabilities']),
    speakerNotesEnabled: _required<bool>(json, 'speakerNotesEnabled'),
    // Hosts before V1.1 do not send it.
    blackedOut: _optional<bool>(json, 'blackedOut') ?? false,
    role: switch (json['role']) {
      // Hosts before V1.1 pair a single phone, which controls the show.
      null || 'presenter' => ClientRole.presenter,
      // An unknown role gets the fewest controls.
      _ => ClientRole.viewer,
    },
    deviceNumber: _optional<int>(json, 'deviceNumber'),
    controlRequested: _optional<bool>(json, 'controlRequested') ?? false,
    sharedTimer: switch (_optional<Map<String, Object?>>(json, 'sharedTimer')) {
      null => null,
      final timer => SharedTimer(
        running: _required<bool>(timer, 'running'),
        elapsed: Duration(milliseconds: _required<int>(timer, 'elapsedMs')),
        minutes: _optional<int>(timer, 'minutes'),
        wasReset: _optional<bool>(timer, 'wasReset') ?? false,
      ),
    },
    drawingCount: _optional<int>(json, 'drawingCount') ?? 0,
    reason: _optional<String>(json, 'reason'),
  );
  if (state.isPresenting &&
      (state.sessionId == null || state.currentSlideId == null)) {
    throw const FormatException('Presenting state without a slide.');
  }
  return state;
}

String encodeCommand({
  required String requestId,
  required SessionState state,
  required PresenterAction action,
  String? slideId,
  int? minutes,
  Stroke? stroke,
}) => jsonEncode({
  'type': 'command',
  'requestId': requestId,
  'sessionId': state.sessionId,
  'expectedRevision': state.revision,
  'action': switch (action) {
    PresenterAction.next => 'next',
    PresenterAction.previous => 'previous',
    PresenterAction.gotoSlide => 'goto_slide',
    PresenterAction.blackout => 'blackout',
    PresenterAction.resume => 'resume',
    PresenterAction.timerSet => 'timer_set',
    PresenterAction.timerPause => 'timer_pause',
    PresenterAction.timerResume => 'timer_resume',
    PresenterAction.timerReset => 'timer_reset',
    PresenterAction.draw => 'draw',
    PresenterAction.undoDrawing => 'undo_drawing',
    PresenterAction.clearDrawings => 'clear_drawings',
  },
  'slideId': ?slideId,
  'minutes': ?minutes,
  'color': ?stroke?.color.name,
  'width': ?stroke?.width.name,
  'points': ?stroke?.points,
});

String encodeControlRequest(String requestId) =>
    jsonEncode({'type': 'control_request', 'requestId': requestId});

/// Without a place, the pointer disappears.
String encodePointer({
  required String sessionId,
  required String slideId,
  ({double x, double y})? place,
}) => jsonEncode({
  'type': 'pointer',
  'sessionId': sessionId,
  'slideId': slideId,
  'active': place != null,
  'x': ?place?.x,
  'y': ?place?.y,
});

/// Missing or unknown capabilities count as unavailable.
Capabilities _capabilities(Object? json) => json is Map<String, Object?>
    ? Capabilities(
        navigate: json['navigate'] == true,
        preview: json['preview'] == true,
        speakerNotes: json['speakerNotes'] == true,
        blackout: json['blackout'] == true,
        sharedTimer: json['sharedTimer'] == true,
        laserPointer: json['laserPointer'] == true,
        drawing: json['drawing'] == true,
      )
    : const Capabilities();

T _required<T extends Object>(Map<String, Object?> json, String name) =>
    _optional<T>(json, name) ?? (throw FormatException('Missing $name.'));

T? _optional<T extends Object>(Map<String, Object?> json, String name) =>
    switch (json[name]) {
      null => null,
      final T value => value,
      _ => throw FormatException('Wrong type for $name.'),
    };

DateTime? _time(Map<String, Object?> json, String name) {
  final text = _optional<String>(json, name);
  if (text == null) {
    return name == 'serverTime'
        ? throw const FormatException('Missing serverTime.')
        : null;
  }
  return DateTime.parse(text);
}
