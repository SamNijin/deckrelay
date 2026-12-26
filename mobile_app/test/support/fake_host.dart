import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:deckrelay/core/network/host_failure.dart';
import 'package:deckrelay/core/network/host_transport.dart';

/// 1x1 PNG.
final tinyPng = base64Decode(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAA'
  'AABJRU5ErkJggg==',
);

/// Scriptable host speaking protocol v1, with slide 4 of 6 hidden.
class FakeHost implements HostTransport {
  FakeHost({this.slide = 1, this.status = 'presenting'});

  static const visible = [1, 2, 3, 5, 6];

  int slide;
  String status;
  int revision = 1;
  int deckRevision = 1;
  String sessionId = 's-1';
  bool notesShared = false;
  bool blackout = false;
  bool canBlackout = true;
  bool viewer = false;
  bool controlRequested = false;
  String? reason;
  String timerAnchor = 'show_begin';
  Duration elapsed = const Duration(minutes: 5);

  /// Thrown by every request while set.
  HostFailure? failure;

  /// When false, tests answer commands themselves.
  bool autoAnswer = true;

  Future<String> Function(int slide) notes = (slide) async => 'Notes $slide';

  final List<Map<String, Object?>> commands = [];
  final List<String> requests = [];
  int controlRequests = 0;
  final List<Map<String, Object?>> pointer = [];
  bool canPoint = false;
  bool canDraw = false;
  int drawings = 0;

  /// Null behaves like a host before V1.1.
  Map<String, Object?>? sharedTimer;
  FakeSocket? socket;
  int connections = 0;
  bool closed = false;

  Map<String, Object?> get state {
    final presenting = status == 'presenting';
    final order = visible.indexOf(slide);
    String? at(int index) => presenting && index >= 0 && index < visible.length
        ? 'slide-${visible[index]}'
        : null;
    return {
      'protocolVersion': 1,
      'sessionId': presenting ? sessionId : null,
      'revision': revision,
      'deckRevision': presenting ? deckRevision : 0,
      'status': status,
      'presentationName': presenting ? '[MOCK] Test deck' : null,
      'totalVisibleSlides': presenting ? visible.length : 0,
      'currentSlideId': at(order),
      'currentDeckIndex': presenting ? slide : null,
      'currentOrder': presenting ? order + 1 : null,
      'previousSlideId': at(order - 1),
      'nextSlideId': at(order + 1),
      'startedAt': presenting ? '2026-01-01T10:00:00Z' : null,
      'reason': reason,
      'serverTime': DateTime.utc(2026, 1, 1, 10).add(elapsed).toIso8601String(),
      'timerAnchor': presenting ? timerAnchor : null,
      'capabilities': {
        'navigate': presenting && !viewer,
        'preview': presenting,
        'speakerNotes': presenting,
        'blackout': presenting && canBlackout && !viewer,
        'sharedTimer': presenting && sharedTimer != null && !viewer,
        'laserPointer': presenting && canPoint && !viewer,
        'drawing': presenting && canDraw && !viewer,
      },
      'speakerNotesEnabled': presenting && notesShared,
      'blackedOut': presenting && blackout,
      'role': viewer ? 'viewer' : 'presenter',
      'deviceNumber': 2,
      'controlRequested': controlRequested,
      'sharedTimer': presenting ? sharedTimer : null,
      'drawingCount': presenting ? drawings : 0,
    };
  }

  /// Applies a change on the computer and broadcasts the new state.
  void change(void Function() update) {
    update();
    revision++;
    broadcast();
  }

  void broadcast() => socket?.add({'type': 'session_state', 'state': state});

  void acknowledge(String requestId, {String? error}) => socket?.add({
    'type': 'command_ack',
    'requestId': requestId,
    'ok': error == null,
    'stateRevision': revision,
    'error': error == null ? null : {'code': error, 'message': 'x'},
  });

  void _onCommand(String text) {
    final command = jsonDecode(text) as Map<String, Object?>;
    if (command['type'] == 'pointer') {
      pointer.add(command);
      return;
    }
    if (command['type'] == 'control_request') {
      controlRequests++;
      return;
    }
    commands.add(command);
    if (autoAnswer) {
      apply(command);
      acknowledge(command['requestId']! as String);
    }
  }

  void apply(Map<String, Object?> command) => change(() {
    if (command['action'] case 'blackout' || 'resume') {
      blackout = command['action'] == 'blackout';
      return;
    }
    if (command['action'] case final String action
        when action.startsWith('timer_')) {
      sharedTimer = {
        ...sharedTimer!,
        if (action == 'timer_set') 'minutes': command['minutes'],
        if (action == 'timer_pause') 'running': false,
        if (action == 'timer_resume') 'running': true,
        if (action == 'timer_reset') ...{'elapsedMs': 0, 'wasReset': true},
      };
      return;
    }
    if (command['action'] case 'draw' || 'undo_drawing' || 'clear_drawings') {
      drawings = switch (command['action']) {
        'draw' => drawings + 1,
        'undo_drawing' => drawings - 1,
        _ => 0,
      };
      return;
    }
    final order = visible.indexOf(slide);
    slide = switch (command['action']) {
      'next' => visible[order + 1],
      'previous' => visible[order - 1],
      _ => int.parse((command['slideId']! as String).split('-').last),
    };
  });

  @override
  Future<Map<String, Object?>> getJson(String path) async {
    requests.add(path);
    if (failure case final failure?) {
      throw failure;
    }
    if (path == '/api/v1/session') {
      return state;
    }
    if (path.endsWith('/slides')) {
      return {
        'sessionId': sessionId,
        'deckRevision': deckRevision,
        'slides': [
          for (final (index, number) in visible.indexed)
            {
              'slideId': 'slide-$number',
              'deckIndex': number,
              'order': index + 1,
              'title': number == 3 ? null : 'Title $number',
              'imagePath': 'unused',
            },
        ],
      };
    }
    final number = int.parse(
      RegExp(r'slide-(\d+)/notes').firstMatch(path)!.group(1)!,
    );
    final text = await notes(number);
    return {
      'sessionId': sessionId,
      'deckRevision': deckRevision,
      'slideId': 'slide-$number',
      'notesStatus': 'available',
      'notesText': text,
    };
  }

  @override
  Future<Uint8List> getBytes(String path) async {
    requests.add(path);
    if (failure case final failure?) {
      throw failure;
    }
    return tinyPng;
  }

  @override
  Future<HostSocket> connect() async {
    if (failure case final failure?) {
      throw failure;
    }
    connections++;
    socket = FakeSocket(_onCommand);
    broadcast();
    return socket!;
  }

  @override
  void close() => closed = true;
}

class FakeSocket implements HostSocket {
  FakeSocket(this._onSend);

  final void Function(String) _onSend;
  final StreamController<String> _messages = StreamController();

  @override
  int? closeCode;

  @override
  Stream<String> get messages => _messages.stream;

  void add(Map<String, Object?> message) {
    if (!_messages.isClosed) {
      _messages.add(jsonEncode(message));
    }
  }

  /// Ends the connection as the host or the network would.
  void drop([int? code]) {
    closeCode = code;
    unawaited(_messages.close());
  }

  @override
  void send(String message) => _onSend(message);

  @override
  void close() => unawaited(_messages.close());
}
