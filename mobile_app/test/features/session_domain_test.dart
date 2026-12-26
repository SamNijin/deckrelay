import 'dart:convert';

import 'package:deckrelay/features/annotations/domain/stroke.dart';
import 'package:deckrelay/features/session/data/session_codec.dart';
import 'package:deckrelay/features/session/domain/session_reducer.dart';
import 'package:deckrelay/features/session/domain/session_state.dart';
import 'package:deckrelay/features/session/domain/session_view.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/protocol_fixtures.dart';

SessionState presenting(int revision) => SessionState(
  revision: revision,
  status: SessionStatus.presenting,
  serverTime: DateTime.utc(2026),
  sessionId: 's',
  deckRevision: 1,
  currentSlideId: 'slide-$revision',
  previousSlideId: 'slide-0',
  nextSlideId: 'slide-99',
  capabilities: const Capabilities(navigate: true),
);

StateReceived received(int revision, {bool opensLink = false}) =>
    StateReceived(presenting(revision), Duration.zero, opensLink: opensLink);

AckReceived ack(String id, int revision, [String? error]) => AckReceived(
  CommandAck(requestId: id, stateRevision: revision, errorCode: error),
);

SessionView run(List<SessionEvent> events) =>
    events.fold(const SessionView(), reduceSession);

void main() {
  group('protocol fixtures', () {
    test('states decode', () {
      final waiting = decodeSessionState(fixture('waitingState'));
      expect(
        (waiting.status, waiting.sessionId),
        (SessionStatus.waiting, null),
      );

      final message = decodeHostMessage(
        jsonEncode(fixture('sessionStateEvent')),
      );
      final state = (message! as StateMessage).state;
      expect(state.currentSlideId, 'slide-5');
      expect((state.currentDeckIndex, state.currentOrder), (5, 4));
      expect(state.timerAnchor, TimerAnchor.showBegin);
      expect(state.capabilities.speakerNotes, isTrue);
    });

    test('acknowledgements decode', () {
      final ok = decodeHostMessage(jsonEncode(fixture('commandAck')));
      expect((ok! as AckMessage).ack.errorCode, isNull);
      final stale = decodeHostMessage(jsonEncode(fixture('staleCommandAck')));
      expect((stale! as AckMessage).ack.errorCode, 'stale_revision');
      final refused = decodeHostMessage(
        jsonEncode(fixture('forbiddenCommandAck')),
      );
      expect((refused! as AckMessage).ack.errorCode, 'forbidden');
    });

    test('command encodes exactly', () {
      final state =
          (decodeHostMessage(jsonEncode(fixture('sessionStateEvent')))!
                  as StateMessage)
              .state;
      final text = encodeCommand(
        requestId: 'example-request-001',
        state: state,
        action: PresenterAction.gotoSlide,
        slideId: 'slide-6',
      );
      expect(jsonDecode(text), fixture('gotoCommand'));
    });

    test('blackout uses explicit commands and is optional', () {
      final before =
          (decodeHostMessage(jsonEncode(fixture('afterNavigationStateEvent')))!
                  as StateMessage)
              .state;
      final text = encodeCommand(
        requestId: 'example-request-003',
        state: before,
        action: PresenterAction.blackout,
      );
      expect(jsonDecode(text), fixture('blackoutCommand'));
      final event = decodeHostMessage(
        jsonEncode(fixture('blackedOutStateEvent')),
      );
      expect((event! as StateMessage).state.blackedOut, isTrue);

      // A V1.0 host sends neither field.
      final old = {...fixture('waitingState')}
        ..remove('blackedOut')
        ..['capabilities'] = {'navigate': true};
      expect(decodeSessionState(old).blackedOut, isFalse);
      expect(decodeSessionState(old).capabilities.blackout, isFalse);
    });

    test('drawing encodes exactly', () {
      final before =
          (decodeHostMessage(jsonEncode(fixture('afterNavigationStateEvent')))!
                  as StateMessage)
              .state;
      final text = encodeCommand(
        requestId: 'example-request-007',
        state: before,
        action: PresenterAction.draw,
        stroke: const Stroke(
          color: StrokeColor.red,
          width: StrokeWidth.thin,
          places: [(x: 0.1, y: 0.2), (x: 0.3, y: 0.40000001)],
        ),
      );
      expect(jsonDecode(text), fixture('drawCommand'));
    });

    test('TC-F-015-01 a long stroke stays small enough and complete', () {
      var stroke = const Stroke(
        color: StrokeColor.yellow,
        width: StrokeWidth.thick,
        places: [(x: 0, y: 0)],
      );
      for (var step = 1; step <= 3000; step++) {
        stroke = stroke.extendedTo((step % 100) / 100, step / 3000);
      }
      stroke = stroke.extendedTo(1.5, 1);
      expect(stroke.places.length, lessThanOrEqualTo(Stroke.maxPlaces));
      expect(stroke.places.first, (x: 0.0, y: 0.0));
      expect(stroke.places.last, (x: 1.0, y: 1.0));
      expect(jsonEncode(stroke.points).length, lessThan(3500));
    });

    test('pointer encodes exactly', () {
      expect(
        jsonDecode(
          encodePointer(
            sessionId: 's-42',
            slideId: 'slide-6',
            place: (x: 0.25, y: 0.5),
          ),
        ),
        fixture('pointerMove'),
      );
      expect(
        jsonDecode(encodePointer(sessionId: 's-42', slideId: 'slide-6')),
        fixture('pointerStop'),
      );
    });

    test('shared timer decodes and is optional', () {
      final before =
          (decodeHostMessage(jsonEncode(fixture('afterNavigationStateEvent')))!
                  as StateMessage)
              .state;
      final text = encodeCommand(
        requestId: 'example-request-006',
        state: before,
        action: PresenterAction.timerSet,
        minutes: 20,
      );
      expect(jsonDecode(text), fixture('timerSetCommand'));
      final paused =
          (decodeHostMessage(jsonEncode(fixture('pausedTimerStateEvent')))!
                  as StateMessage)
              .state
              .sharedTimer!;
      expect((paused.running, paused.minutes), (false, 20));
      expect(paused.elapsed, const Duration(minutes: 13));
      expect(decodeSessionState(fixture('waitingState')).sharedTimer, isNull);
    });

    test('viewer state turns off every command and role is optional', () {
      final state =
          (decodeHostMessage(jsonEncode(fixture('viewerStateEvent')))!
                  as StateMessage)
              .state;
      expect(state.isViewer, isTrue);
      expect((state.deviceNumber, state.controlRequested), (2, true));
      expect(
        jsonDecode(encodeControlRequest('example-request-005')),
        fixture('controlRequest'),
      );
      final view = run([StateReceived(state, Duration.zero, opensLink: true)]);
      expect((view.canNavigate, view.canSetBlackout), (false, false));

      SessionState withRole(Object? role) =>
          decodeSessionState({...fixture('waitingState'), 'role': role});
      expect(withRole(null).isViewer, isFalse);
      expect(withRole('later').isViewer, isTrue);
    });

    test('unknown additions are tolerated and broken messages are not', () {
      expect(decodeHostMessage('{"type":"later"}'), isNull);
      final state = {...fixture('waitingState'), 'added': 1};
      state['capabilities'] = {'laser': true};
      expect(decodeSessionState(state).capabilities.navigate, isFalse);
      for (final change in [
        {'revision': '1'},
        {'status': 'other'},
        {'protocolVersion': 2},
        {'status': 'presenting'},
        {'serverTime': null},
      ]) {
        expect(
          () => decodeSessionState({...fixture('waitingState'), ...change}),
          throwsFormatException,
        );
      }
    });
  });

  group('TC-F-004-01 reducer', () {
    test('keeps the newest revision', () {
      final view = run([
        received(5, opensLink: true),
        received(7),
        received(6),
      ]);
      expect(view.state!.revision, 7);
    });

    test('a new connection replaces state even with a lower revision', () {
      final view = run([
        received(50, opensLink: true),
        const LinkLost(),
        received(60),
        received(2, opensLink: true),
      ]);
      expect((view.state!.revision, view.isLive), (2, true));
    });

    test('needs both answer and state, in either order', () {
      final sent = run([received(5, opensLink: true), const CommandSent('a')]);
      expect(sent.canNavigate, isFalse);

      final ackFirst = reduceSession(sent, ack('a', 6));
      expect(ackFirst.canNavigate, isFalse);
      expect(ackFirst.state!.currentSlideId, 'slide-5');
      expect(reduceSession(ackFirst, received(6)).canNavigate, isTrue);

      final stateFirst = reduceSession(sent, received(6));
      expect(stateFirst.canNavigate, isFalse);
      expect(reduceSession(stateFirst, ack('a', 6)).canNavigate, isTrue);
    });

    test('ignores answers to other commands', () {
      final view = run([
        received(5, opensLink: true),
        const CommandSent('a'),
        ack('b', 5),
      ]);
      expect(view.pending!.requestId, 'a');
    });

    test('a refused command keeps the confirmed slide and explains itself', () {
      final view = run([
        received(5, opensLink: true),
        const CommandSent('a'),
        ack('a', 5, 'busy'),
      ]);
      expect(view.state!.currentSlideId, 'slide-5');
      expect(view.notice, contains('busy'));
      expect(view.canNavigate, isTrue);
    });
  });

  test('TC-F-011-01 a lost link disables controls and drops the command', () {
    final view = run([
      received(5, opensLink: true),
      const CommandSent('a'),
      const LinkLost(),
    ]);
    expect(view.state!.revision, 5);
    expect((view.isLive, view.canNavigate, view.pending), (false, false, null));
    expect(view.notice, unconfirmedNotice);
  });
}
