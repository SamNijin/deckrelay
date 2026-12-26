import 'dart:async';

import 'package:deckrelay/core/network/host_failure.dart';
import 'package:deckrelay/features/connection/application/connection_controller.dart';
import 'package:deckrelay/features/notes/application/notes_controller.dart';
import 'package:deckrelay/features/notes/domain/notes_view.dart';
import 'package:deckrelay/features/preview/application/preview_providers.dart';
import 'package:deckrelay/features/session/application/session_controller.dart';
import 'package:deckrelay/features/session/domain/session_view.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_host.dart';
import '../support/harness.dart';

const _unreachable = HostFailure(HostFailureKind.unreachable, 'offline');

void main() {
  late Harness harness;
  late ProviderContainer container;

  /// Lets queued events and the 10 ms test backoff finish.
  Future<void> settle() =>
      Future<void>.delayed(const Duration(milliseconds: 40));

  Future<void> start([FakeHost? host]) async {
    harness = Harness(host: host);
    container = ProviderContainer(overrides: harness.overrides);
    addTearDown(container.dispose);
    container.listen(sessionProvider, (_, _) {});
    container.listen(notesProvider, (_, _) {});
    container.listen(previewCacheProvider, (_, _) {});
    await settle();
  }

  SessionView view() => container.read(sessionProvider);
  SessionController session() => container.read(sessionProvider.notifier);
  NotesView notes() => container.read(notesProvider);

  test('confirms navigation only from host state', () async {
    await start();
    expect(await session().navigate(NavigationAction.next), isTrue);
    expect(view().state!.currentSlideId, 'slide-2');
    expect(harness.host.commands.single['expectedRevision'], 1);
  });

  test('TC-F-006-01 sends nothing at the ends or while pending', () async {
    await start();
    harness.host.autoAnswer = false;
    expect(await session().navigate(NavigationAction.previous), isFalse);
    unawaited(session().navigate(NavigationAction.next));
    expect(await session().navigate(NavigationAction.next), isFalse);
    expect(harness.host.commands, hasLength(1));
  });

  test('TC-F-011-02 reconnects without repeating the lost command', () async {
    await start();
    harness.host.autoAnswer = false;
    final moved = session().navigate(NavigationAction.next);
    harness.host.failure = _unreachable;
    harness.host.socket!.drop();
    expect(await moved, isFalse);
    await settle();
    expect(view().link, LinkStatus.reconnecting);
    expect(view().state!.currentSlideId, 'slide-1');

    harness.host
      ..failure = null
      ..slide = 5
      ..revision = 9;
    await settle();
    expect(view().isLive, isTrue);
    expect(view().state!.currentSlideId, 'slide-5');
    expect(harness.host.commands, hasLength(1));
  });

  test('TC-F-011-01 revocation clears the credential', () async {
    await start();
    harness.host.socket!.drop(4401);
    await settle();
    final connection = container.read(connectionProvider).value!;
    expect(connection.credential, isNull);
    expect(connection.notice, contains('Pair this phone again'));
    expect(harness.credentials.value, isNull);
    expect(harness.host.closed, isTrue);
    expect(harness.host.connections, 1);
  });

  for (final kind in [
    HostFailureKind.unauthorized,
    HostFailureKind.pinMismatch,
  ]) {
    test('TC-F-011-01 ${kind.name} requires pairing again', () async {
      await start(FakeHost()..failure = HostFailure(kind, 'x'));
      expect(container.read(connectionProvider).value!.credential, isNull);
      expect(harness.credentials.value, isNull);
    });
  }

  test('a replaced connection waits for the user', () async {
    await start();
    harness.host.socket!.drop(4409);
    await settle();
    expect(view().link, LinkStatus.replaced);
    expect(harness.host.connections, 1);
    session().reconnect();
    await settle();
    expect(view().isLive, isTrue);
  });

  test('a malformed message rebuilds the link', () async {
    await start();
    harness.host.socket!.add({'type': 'session_state'});
    await settle();
    expect((harness.host.connections, view().isLive), (2, true));
  });

  test('resume refreshes the snapshot used by the timer', () async {
    await start();
    harness.host.elapsed = const Duration(minutes: 9);
    harness.clock.value = const Duration(seconds: 3);
    await session().resume();
    expect(view().state!.serverTime, DateTime.utc(2026, 1, 1, 10, 9));
    expect(view().receivedAt, const Duration(seconds: 3));
  });

  group('TC-F-008-01 notes', () {
    test('follow sharing and the confirmed slide', () async {
      await start();
      expect(notes().status, NotesStatus.disabled);
      harness.host.change(() => harness.host.notesShared = true);
      await settle();
      expect(notes().text, 'Notes 1');
      harness.host.change(() => harness.host.slide = 2);
      await settle();
      expect(notes().text, 'Notes 2');
    });

    test('late answers are dropped after disable and slide change', () async {
      final late = {1: Completer<String>(), 2: Completer<String>()};
      final host = FakeHost()
        ..notesShared = true
        ..notes = (slide) => late[slide]!.future;
      await start(host);
      expect(notes().status, NotesStatus.loading);
      host.change(() => host.slide = 2);
      await settle();
      late[1]!.complete('Notes 1');
      await settle();
      expect(notes().status, NotesStatus.loading);

      host.change(() => host.notesShared = false);
      await settle();
      late[2]!.complete('Notes 2');
      await settle();
      expect((notes().status, notes().text), (NotesStatus.disabled, ''));
    });

    test('are cleared when the link drops', () async {
      await start(FakeHost()..notesShared = true);
      expect(notes().text, 'Notes 1');
      harness.host.failure = _unreachable;
      harness.host.socket!.drop();
      await settle();
      expect((notes().status, notes().text), (NotesStatus.none, ''));
    });
  });

  test('TC-F-005-01 images leave the cache with their session', () async {
    await start();
    final cache = container.read(previewCacheProvider);
    const key = (sessionId: 's-1', deckRevision: 1, slideId: 'slide-1');
    await container.read(previewProvider(key).future);
    expect(cache.length, 1);

    harness.host.failure = _unreachable;
    harness.host.socket!.drop();
    await settle();
    expect(cache.length, 1, reason: 'the stale slide stays visible');

    harness.host
      ..failure = null
      ..sessionId = 's-2';
    await settle();
    expect(cache.length, 0);
  });
}
