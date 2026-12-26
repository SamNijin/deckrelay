import 'dart:async';
import 'dart:math';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/composition/ports.dart';
import '../../../core/network/host_failure.dart';
import '../../../core/network/host_transport.dart';
import '../../annotations/domain/stroke.dart';
import '../../connection/application/connection_controller.dart';
import '../data/session_codec.dart';
import '../domain/session_reducer.dart';
import '../domain/session_view.dart';

const _sessionPath = '/api/v1/session';
const _revokedCloseCode = 4401;
const _replacedCloseCode = 4409;

/// How long a command may stay unanswered before the link is rebuilt to learn the real state.
const commandTimeout = Duration(seconds: 10);

final sessionProvider = NotifierProvider<SessionController, SessionView>(
  SessionController.new,
);

/// Keeps one connection to the paired host, feeds the reducer and sends commands. All modes and the
/// picker use this controller, so only one command can ever be pending.
class SessionController extends Notifier<SessionView> {
  final Random _random = Random.secure();

  HostSocket? _socket;
  Timer? _commandTimer;
  Completer<void>? _retryNow;
  Completer<bool>? _result;

  @override
  SessionView build() {
    final transport = ref.watch(hostTransportProvider);
    if (transport != null) {
      var active = true;
      ref.onDispose(() {
        active = false;
        _socket?.close();
        _socket = null;
        _commandTimer?.cancel();
        _finishCommand(false);
        _wake();
      });
      // Starts after build returns, because the loop changes this notifier's state.
      unawaited(Future(() => _run(transport, () => active)));
    }
    return const SessionView();
  }

  /// Hides the slide from the audience or shows it again. Completes with true only when the host
  /// confirmed it.
  Future<bool> setBlackout({required bool blackout}) =>
      send(blackout ? PresenterAction.blackout : PresenterAction.resume);

  /// Sends one command. Completes with true only when the host confirmed the result.
  Future<bool> send(
    PresenterAction action, {
    String? slideId,
    int? minutes,
    Stroke? stroke,
  }) {
    final session = state.state;
    final allowed = switch (action) {
      PresenterAction.next => state.canGoNext,
      PresenterAction.previous => state.canGoPrevious,
      PresenterAction.gotoSlide => state.canNavigate && slideId != null,
      PresenterAction.blackout ||
      PresenterAction.resume => state.canSetBlackout,
      PresenterAction.timerSet ||
      PresenterAction.timerPause ||
      PresenterAction.timerResume ||
      PresenterAction.timerReset => state.canChangeTimer,
      PresenterAction.draw => state.canDraw && stroke != null,
      PresenterAction.undoDrawing ||
      PresenterAction.clearDrawings => state.canDraw,
    };
    final socket = _socket;
    if (!allowed || session == null || socket == null) {
      return Future.value(false);
    }
    final requestId = _newRequestId();
    final result = _result = Completer<bool>();
    _dispatch(CommandSent(requestId));
    socket.send(
      encodeCommand(
        requestId: requestId,
        state: session,
        action: action,
        slideId: slideId,
        minutes: minutes,
        stroke: stroke,
      ),
    );
    _commandTimer = Timer(commandTimeout, socket.close);
    return result.future;
  }

  /// Asks the operator for control. The host's next state shows that it arrived; control itself
  /// changes only when the operator agrees on the computer.
  void askForControl() {
    if (state.canAskForControl) {
      _socket?.send(encodeControlRequest(_newRequestId()));
    }
  }

  /// Shows the pointer on [slideId]. Not acknowledged; the next move replaces it.
  void movePointer({
    required String slideId,
    required double x,
    required double y,
  }) {
    if (state.canPoint) {
      _sendPointer(slideId, (x: x, y: y));
    }
  }

  void stopPointer() => _sendPointer(state.state?.currentSlideId ?? '', null);

  void _sendPointer(String slideId, ({double x, double y})? place) =>
      _socket?.send(
        encodePointer(
          sessionId: state.state?.sessionId ?? '',
          slideId: slideId,
          place: place,
        ),
      );

  /// Checks reality after the app was in the background: refreshes a live link, which also
  /// realigns the timer, or skips the remaining reconnect delay.
  Future<void> resume() async {
    final transport = ref.read(hostTransportProvider);
    final socket = _socket;
    if (transport == null || socket == null) {
      _wake();
      return;
    }
    try {
      final fresh = decodeSessionState(await transport.getJson(_sessionPath));
      if (identical(socket, _socket)) {
        _dispatch(StateReceived(fresh, _now()));
      }
    } on HostFailure {
      socket.close();
    } on FormatException {
      socket.close();
    }
  }

  /// Takes the connection back after another screen of this phone replaced it.
  void reconnect() => _wake();

  void noticeShown() => _dispatch(const NoticeShown());

  Future<void> _run(HostTransport transport, bool Function() isActive) async {
    var attempt = 0;
    while (isActive()) {
      try {
        // Separates a rejected credential from an unreachable host before the upgrade.
        await transport.getJson(_sessionPath);
        if (!isActive()) {
          return;
        }
        final socket = await transport.connect();
        if (!isActive()) {
          socket.close();
          return;
        }
        _socket = socket;
        if (await _listen(socket, isActive)) {
          attempt = 0;
        }
        if (!isActive()) {
          return;
        }
        _socket = null;
        if (socket.closeCode == _revokedCloseCode) {
          await _reject('Access has ended. Pair this phone again.');
          return;
        }
        if (socket.closeCode == _replacedCloseCode) {
          _endLink(const LinkReplaced());
          await _pause(null);
          continue;
        }
      } on HostFailure catch (failure) {
        if (!isActive()) {
          return;
        }
        if (failure.kind == HostFailureKind.unauthorized) {
          await _reject(failure.message);
          return;
        }
        if (failure.kind == HostFailureKind.pinMismatch) {
          await _reject(
            'The computer has a new identity. If you restarted its '
            'connection, scan the new code.',
          );
          return;
        }
      }
      _endLink(const LinkLost());
      await _pause(ref.read(backoffProvider).delay(attempt++));
    }
  }

  /// Feeds messages to the reducer until the socket ends. Returns whether any state arrived.
  Future<bool> _listen(HostSocket socket, bool Function() isActive) async {
    var opened = false;
    await for (final text in socket.messages) {
      if (!isActive()) {
        break;
      }
      try {
        switch (decodeHostMessage(text)) {
          case StateMessage(:final state):
            _dispatch(StateReceived(state, _now(), opensLink: !opened));
            opened = true;
          case AckMessage(:final ack):
            _dispatch(AckReceived(ack));
          case null:
            break;
        }
      } on FormatException {
        socket.close();
        break;
      }
    }
    return opened;
  }

  void _dispatch(SessionEvent event) {
    final before = state;
    final after = reduceSession(before, event);
    if (identical(before, after)) {
      return;
    }
    state = after;
    if (before.pending != null && after.pending == null) {
      _commandTimer?.cancel();
      _finishCommand(
        after.isLive && before.pending != null && after.notice == null,
      );
    }
  }

  void _endLink(SessionEvent event) {
    _socket = null;
    _dispatch(event);
  }

  Future<void> _reject(String notice) =>
      ref.read(connectionProvider.notifier).disconnect(notice: notice);

  void _finishCommand(bool confirmed) {
    _result?.complete(confirmed);
    _result = null;
  }

  /// Waits for [delay], or for [_wake] alone when it is null.
  Future<void> _pause(Duration? delay) async {
    final wake = _retryNow = Completer<void>();
    final timer = delay == null ? null : Timer(delay, _wake);
    await wake.future;
    timer?.cancel();
  }

  void _wake() {
    final wake = _retryNow;
    _retryNow = null;
    wake?.complete();
  }

  Duration _now() => ref.read(monotonicClockProvider).now();

  String _newRequestId() => List.generate(
    16,
    (_) => _random.nextInt(256).toRadixString(16).padLeft(2, '0'),
  ).join();
}
