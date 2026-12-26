@Tags(['e2e'])
library;

import 'dart:convert';

import 'package:deckrelay/app/composition/ports.dart';
import 'package:deckrelay/features/annotations/application/drawing_controller.dart';
import 'package:deckrelay/features/annotations/domain/stroke.dart';
import 'package:deckrelay/features/connection/application/connection_controller.dart';
import 'package:deckrelay/features/notes/application/notes_controller.dart';
import 'package:deckrelay/features/notes/domain/notes_view.dart';
import 'package:deckrelay/features/preview/application/preview_providers.dart';
import 'package:deckrelay/features/session/application/session_controller.dart';
import 'package:deckrelay/features/session/domain/session_state.dart';
import 'package:deckrelay/features/session/domain/session_view.dart';
import 'package:deckrelay/features/timer/application/timer_provider.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/harness.dart';
import 'dev_host.dart';

/// The app's real networking and state against the real .NET server over TLS. Only the slides, the
/// secure storage and the camera are replaced.
void main() {
  if (devHostPath == null) {
    test('needs $devHostVariable', () {}, skip: 'Set $devHostVariable.');
    return;
  }

  late DevHost host;
  late MemoryCredentialStore credentials;
  late ProviderContainer phone;

  setUp(() async {
    host = await DevHost.start();
    credentials = MemoryCredentialStore();
    phone = ProviderContainer(
      overrides: [
        credentialStoreProvider.overrideWithValue(credentials),
        settingsStoreProvider.overrideWithValue(MemorySettingsStore()),
        allowLoopbackHostProvider.overrideWithValue(true),
      ],
    );
    phone
      ..listen(sessionProvider, (_, _) {})
      ..listen(notesProvider, (_, _) {})
      ..listen(drawingProvider, (_, _) {})
      ..listen(previewCacheProvider, (_, _) {});
    await phone.read(connectionProvider.future);
  });

  tearDown(() async {
    phone.dispose();
    await host.stop();
  });

  Future<void> until(bool Function() condition, String description) async {
    final limit = DateTime.now().add(const Duration(seconds: 10));
    while (!condition()) {
      if (DateTime.now().isAfter(limit)) {
        fail('Timed out: $description');
      }
      await Future<void>.delayed(const Duration(milliseconds: 10));
    }
  }

  SessionView view() => phone.read(sessionProvider);
  Future<void> onSlide(String id) =>
      until(() => view().isLive && view().state?.currentSlideId == id, id);
  Future<void> pair() =>
      phone.read(connectionProvider.notifier).pairWithQr(host.qrText);

  test('TC-F-012-02 pairing, state, navigation, previews and notes', () async {
    await pair();
    await until(() => view().isLive, 'live');
    expect(view().state!.status, SessionStatus.waiting);

    await host.run('show 3');
    await onSlide('slide-3');
    expect(view().state!.presentationName, startsWith('[MOCK]'));
    expect(phone.read(timerProvider)!.sinceAttachment, isFalse);

    // Slide 4 is hidden.
    final session = phone.read(sessionProvider.notifier);
    expect(await session.send(PresenterAction.next), isTrue);
    expect(view().state!.currentDeckIndex, 5);
    expect(
      await session.send(PresenterAction.gotoSlide, slideId: 'slide-12'),
      isTrue,
    );
    expect(view().state!.currentDeckIndex, 12);

    final slides = await phone.read(slideListProvider.future);
    expect(slides, hasLength(18));
    final image = await phone.read(
      previewProvider((
        sessionId: view().state!.sessionId!,
        deckRevision: view().state!.deckRevision,
        slideId: 'slide-12',
      )).future,
    );
    expect(image.sublist(1, 4), utf8.encode('PNG'));

    expect(phone.read(notesProvider).status, NotesStatus.disabled);
    await host.run('notes on');
    await until(
      () => phone.read(notesProvider).text.contains('slide 12'),
      'notes',
    );
    await host.run('notes off');
    await until(
      () => phone.read(notesProvider).status == NotesStatus.disabled,
      'notes cleared',
    );
  });

  test('TC-F-004-02 changes on the computer reach the phone', () async {
    await host.run('show');
    await pair();
    await onSlide('slide-1');
    final watch = Stopwatch()..start();
    await host.run('goto 9');
    await onSlide('slide-9');
    expect(watch.elapsed, lessThan(const Duration(seconds: 1)));

    await host.run('goto 11');
    await until(
      () => view().state!.status == SessionStatus.unsupported,
      'hidden slide',
    );
    expect(view().state!.reason, 'current_slide_hidden');
    await host.run('end');
    await until(
      () => view().state!.status == SessionStatus.waiting,
      'show ended',
    );
  });

  test('TC-F-016-02 black screen and back on the real host', () async {
    await host.run('show 3');
    await pair();
    await onSlide('slide-3');
    final session = phone.read(sessionProvider.notifier);
    expect(await session.setBlackout(blackout: true), isTrue);
    expect(view().state!.blackedOut, isTrue);
    expect(await session.send(PresenterAction.next), isFalse);
    expect(await session.setBlackout(blackout: false), isTrue);
    expect(view().state!.blackedOut, isFalse);
    expect(view().state!.currentSlideId, 'slide-3');

    await host.run('black on');
    await until(() => view().state!.blackedOut, 'black from the PC');
  });

  test('TC-F-017-02 two phones, handoff and revoke', () async {
    await host.run('show 3');
    await pair();
    await onSlide('slide-3');
    final other = ProviderContainer(
      overrides: [
        credentialStoreProvider.overrideWithValue(MemoryCredentialStore()),
        settingsStoreProvider.overrideWithValue(MemorySettingsStore()),
        allowLoopbackHostProvider.overrideWithValue(true),
      ],
    );
    addTearDown(other.dispose);
    other.listen(sessionProvider, (_, _) {});
    await other.read(connectionProvider.future);
    await host.run('pair');
    await other.read(connectionProvider.notifier).pairWithQr(host.qrText);
    SessionView second() => other.read(sessionProvider);
    await until(() => second().state?.currentSlideId == 'slide-3', 'second');
    expect((view().state!.isViewer, second().state!.isViewer), (false, true));

    other.read(sessionProvider.notifier).askForControl();
    await until(() => second().state!.controlRequested, 'request arrived');
    expect(second().state!.isViewer, isTrue);
    await host.run('control 2');
    await until(
      () => view().state!.isViewer && !second().state!.isViewer,
      'handoff',
    );
    final first = phone.read(sessionProvider.notifier);
    expect(await first.send(PresenterAction.next), isFalse);
    expect(
      await other.read(sessionProvider.notifier).send(PresenterAction.next),
      isTrue,
    );
    await onSlide('slide-5');

    // The new presenter's timer reaches the former one.
    expect(
      await other
          .read(sessionProvider.notifier)
          .send(PresenterAction.timerSet, minutes: 20),
      isTrue,
    );
    await until(
      () => view().state!.sharedTimer?.minutes == 20,
      'shared countdown',
    );
    expect(await first.send(PresenterAction.timerPause), isFalse);
    expect(view().state!.currentSlideId, 'slide-5');

    await host.run('revoke 2');
    await until(
      () => other.read(connectionProvider).value!.credential == null,
      'second revoked',
    );
    expect(view().isLive, isTrue);
  });

  test('TC-F-014-02 pointer reaches the real host and leaves again', () async {
    await host.run('show 3');
    await pair();
    await onSlide('slide-3');
    final session = phone.read(sessionProvider.notifier)
      ..movePointer(slideId: 'slide-3', x: 0.25, y: 0.5);
    // The same connection answers in order, so the move was handled by then.
    expect(await session.setBlackout(blackout: false), isTrue);
    expect(
      (await host.run('status'))['pointer'],
      allOf(containsPair('x', 0.25), containsPair('y', 0.5)),
    );
    session.stopPointer();
    expect(await session.setBlackout(blackout: false), isTrue);
    expect((await host.run('status'))['pointer'], isNull);
  });

  test('TC-F-015-02 drawings on the real host end with the slide', () async {
    await host.run('show 3');
    await pair();
    await onSlide('slide-3');
    final drawing = phone.read(drawingProvider.notifier);
    for (var line = 0; line < 3; line++) {
      drawing
        ..start(0.1, 0.1, StrokeColor.green, StrokeWidth.thick)
        ..move(0.9, 0.5 + line / 10)
        ..end();
    }
    await until(() => view().state!.drawingCount == 3, 'three drawings');
    await until(() => view().pending == null, 'idle');
    await drawing.undo();
    expect((await host.run('status'))['drawings'], 2);
    await host.run('goto 5');
    await onSlide('slide-5');
    expect(view().state!.drawingCount, 0);
    expect(phone.read(drawingProvider).confirmed, isEmpty);
  });

  test('TC-F-011-02 reconnects to the current slide', () async {
    await host.run('show');
    await pair();
    await onSlide('slide-1');
    // A second connection with the same credential replaces the first one.
    final transport = phone.read(transportFactoryProvider)(credentials.value!);
    final other = await transport.connect();
    await other.messages.first;
    await until(() => view().link == LinkStatus.replaced, 'replaced');
    await host.run('goto 7');
    phone.read(sessionProvider.notifier).reconnect();
    await onSlide('slide-7');
    transport.close();
  });

  test('TC-F-003-02 revocation ends access at once', () async {
    await pair();
    await until(() => view().isLive, 'live');
    await host.run('revoke');
    await until(
      () => phone.read(connectionProvider).value!.credential == null,
      'credential removed',
    );
    expect(credentials.value, isNull);
    await host.run('pair');
    await pair();
    await until(() => view().isLive, 'paired again');
  });

  test('TC-F-003-01 a wrong fingerprint never reaches the host', () async {
    final offer = jsonDecode(host.qrText) as Map<String, Object?>;
    final real = offer['certSha256']! as String;
    offer['certSha256'] =
        (real.startsWith('0') ? '1' : '0') + real.substring(1);
    final connection = phone.read(connectionProvider.notifier);
    await connection.pairWithQr(jsonEncode(offer));
    expect(
      phone.read(connectionProvider).value!.notice,
      contains('could not prove its identity'),
    );
    // The single-use code is untouched, so the correct payload still works.
    await pair();
    await until(() => view().isLive, 'live');
  });
}
