import 'package:deckrelay/app/app.dart';
import 'package:deckrelay/core/network/host_failure.dart';
import 'package:deckrelay/features/settings/domain/settings.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_host.dart';
import '../support/harness.dart';

void main() {
  /// Pumps past async gaps. `pumpAndSettle` would never end, because the timer ticks.
  Future<void> settle(WidgetTester tester) async {
    for (var frame = 0; frame < 12; frame++) {
      await tester.pump(const Duration(milliseconds: 50));
    }
  }

  Future<Harness> open(
    WidgetTester tester, {
    FakeHost? host,
    bool paired = true,
    Settings settings = const Settings(),
    Size size = const Size(400, 800),
    double textScale = 1,
  }) async {
    tester.view.physicalSize = size;
    tester.view.devicePixelRatio = 1;
    tester.platformDispatcher.textScaleFactorTestValue = textScale;
    addTearDown(tester.view.reset);
    addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
    final harness = Harness(host: host, paired: paired, settings: settings);
    await tester.pumpWidget(
      ProviderScope(overrides: harness.overrides, child: const DeckRelayApp()),
    );
    await settle(tester);
    // Unmounts before the timer check at the end of the test.
    addTearDown(() => tester.pumpWidget(const SizedBox()));
    return harness;
  }

  bool enabled(WidgetTester tester, String label) => tester
      .widget<ButtonStyleButton>(
        find.ancestor(
          of: find.text(label),
          matching: find.bySubtype<ButtonStyleButton>(),
        ),
      )
      .enabled;

  Future<void> choose(WidgetTester tester, String option) async {
    await tester.tap(find.byTooltip('Modes and options'));
    await settle(tester);
    await tester.tap(
      find.ancestor(
        of: find.text(option),
        matching: find.bySubtype<PopupMenuItem<VoidCallback>>(),
      ),
    );
    await settle(tester);
  }

  testWidgets('shows the logo before pairing', (tester) async {
    await open(tester, paired: false);
    expect(
      find.image(const AssetImage('assets/images/logo.png')),
      findsOneWidget,
    );
  });

  testWidgets('opens the license texts before pairing', (tester) async {
    await open(tester, paired: false);
    await tester.tap(find.byTooltip('Licenses'));
    await settle(tester);
    expect(find.byType(LicensePage), findsOneWidget);
  });

  testWidgets('pairs manually and shows why pairing failed', (tester) async {
    final harness = await open(tester, paired: false);
    Future<void> submit(String fingerprint) async {
      await tester.tap(find.text('Enter details manually'));
      await settle(tester);
      final fields = find.byType(TextField);
      await tester.enterText(fields.at(0), 'https://192.168.1.10:8765');
      await tester.enterText(fields.at(1), fingerprint);
      await tester.enterText(fields.at(2), 'code');
      await tester.tap(find.text('Pair'));
      await settle(tester);
    }

    await submit('12');
    expect(find.textContaining('64 hexadecimal'), findsOneWidget);
    harness.pairing.answer = (_) async =>
        throw const HostFailure(HostFailureKind.pinMismatch, 'Wrong identity.');
    await submit('ab' * 32);
    expect(find.text('Wrong identity.'), findsOneWidget);
    harness.pairing.answer = (_) async => credential;
    await submit('ab' * 32);
    expect(find.text('[MOCK] Test deck'), findsOneWidget);
    expect(harness.credentials.value, same(credential));
  });

  testWidgets('moves from waiting to presenting and back', (tester) async {
    final harness = await open(tester, host: FakeHost(status: 'waiting'));
    expect(find.text('Ready'), findsOneWidget);
    expect(harness.screen.enabled, isFalse);
    harness.host.change(() => harness.host.status = 'presenting');
    await settle(tester);
    expect(find.text('Next'), findsOneWidget);
    expect(harness.screen.enabled, isTrue);
    harness.host.change(() => harness.host.status = 'waiting');
    await settle(tester);
    expect(find.text('Ready'), findsOneWidget);
    expect(harness.screen.enabled, isFalse);
  });

  for (final (reason, title) in [
    ('presentation_app_not_running', 'PowerPoint is not running'),
    ('presentation_app_not_connected', 'PowerPoint is open but not connected'),
    ('presentation_app_unreachable', 'PowerPoint is not answering'),
  ]) {
    testWidgets('BUG_0002 $reason has its own message', (tester) async {
      await open(
        tester,
        host: FakeHost(status: 'unavailable')..reason = reason,
      );
      expect(find.text(title), findsOneWidget);
    });
  }

  testWidgets('explains unsupported shows and offers no controls', (
    tester,
  ) async {
    await open(
      tester,
      host: FakeHost(status: 'unsupported')..reason = 'custom_show',
    );
    expect(find.textContaining('Custom shows'), findsOneWidget);
    expect(find.text('Next'), findsNothing);
  });

  testWidgets('TC-F-006-01 disables the buttons at both ends', (tester) async {
    final harness = await open(tester);
    expect(enabled(tester, 'Previous'), isFalse);
    expect(find.text('Start of show'), findsOneWidget);
    harness.host.change(() => harness.host.slide = 6);
    await settle(tester);
    expect(enabled(tester, 'Next'), isFalse);
    expect(find.text('Slide 6, 5 of 5 visible'), findsOneWidget);
  });

  testWidgets('TC-F-006-02 a double tap sends one command', (tester) async {
    final harness = await open(tester);
    harness.host.autoAnswer = false;
    await tester.tap(find.text('Next'));
    await tester.tap(find.text('Next'));
    await settle(tester);
    expect(harness.host.commands, hasLength(1));
    expect(find.text('Slide 1, 1 of 5 visible'), findsOneWidget);
  });

  testWidgets('TC-F-016-01 black screen blocks slide changes until shown', (
    tester,
  ) async {
    final harness = await open(tester, host: FakeHost(slide: 3));
    await tester.tap(find.byTooltip('Make screen black'));
    await settle(tester);
    expect(find.text('The screen is black'), findsOneWidget);
    expect(find.byTooltip('Make screen black'), findsNothing);
    expect(enabled(tester, 'Next'), isFalse);
    expect(enabled(tester, 'Previous'), isFalse);

    await tester.tap(find.byTooltip('Show slide'));
    await settle(tester);
    expect(find.text('The screen is black'), findsNothing);
    expect(enabled(tester, 'Next'), isTrue);
    expect(harness.host.slide, 3);
    expect(harness.host.commands.map((command) => command['action']), [
      'blackout',
      'resume',
    ]);
  });

  testWidgets('TC-F-016-01 follows the PC and hides what is unsupported', (
    tester,
  ) async {
    final harness = await open(tester);
    bool canShowSlide() =>
        tester
            .widget<IconButton>(
              find.ancestor(
                of: find.byIcon(Icons.visibility),
                matching: find.byType(IconButton),
              ),
            )
            .onPressed !=
        null;
    harness.host.change(() => harness.host.blackout = true);
    await settle(tester);
    expect(find.text('The screen is black'), findsOneWidget);
    harness.host.failure = const HostFailure(HostFailureKind.unreachable, 'x');
    harness.host.socket!.drop();
    await settle(tester);
    expect(canShowSlide(), isFalse);
    harness.host.failure = null;
    await settle(tester);
    expect(canShowSlide(), isTrue);

    harness.host.change(() {
      harness.host
        ..blackout = false
        ..canBlackout = false;
    });
    await settle(tester);
    expect(find.byTooltip('Make screen black'), findsNothing);
  });

  for (final mode in PresentationMode.values) {
    testWidgets('TC-F-017-01 a viewer has no controls in ${mode.name} mode', (
      tester,
    ) async {
      final harness = await open(
        tester,
        settings: Settings(mode: mode),
        size: const Size(360, 640),
        textScale: 2,
      );
      expect(find.text('Next'), findsOneWidget);

      harness.host.change(() => harness.host.viewer = true);
      await settle(tester);
      expect(find.text('Viewing only').hitTestable(), findsOneWidget);
      expect(find.text('Next'), findsNothing);
      expect(find.text('Ask for control').hitTestable(), findsOneWidget);
      expect(find.byTooltip('Make screen black'), findsNothing);
      await tester.tap(find.byTooltip('Change slide'));
      await settle(tester);
      await tester.tap(find.text('2'), warnIfMissed: false);
      await settle(tester);
      expect(harness.host.commands, isEmpty);

      await tester.pageBack();
      await settle(tester);
      harness.host.change(() => harness.host.viewer = false);
      await settle(tester);
      expect(enabled(tester, 'Next'), isTrue);
    });
  }

  testWidgets('a viewer asks for control once and waits for the computer', (
    tester,
  ) async {
    final harness = await open(tester, host: FakeHost()..viewer = true);
    expect(find.textContaining('This is device 2.'), findsOneWidget);
    await tester.tap(find.text('Ask for control'));
    await settle(tester);
    expect(harness.host.controlRequests, 1);
    // Nothing changes until the computer confirms that the request arrived.
    expect(find.text('Ask for control'), findsOneWidget);

    harness.host.change(() => harness.host.controlRequested = true);
    await settle(tester);
    expect(enabled(tester, 'Asked for control'), isFalse);
    harness.host.change(() {
      harness.host
        ..viewer = false
        ..controlRequested = false;
    });
    await settle(tester);
    expect(enabled(tester, 'Next'), isTrue);
  });

  testWidgets('TC-F-007-01 picker marks the slide and cancel sends nothing', (
    tester,
  ) async {
    final harness = await open(tester);
    await tester.tap(find.byTooltip('Change slide'));
    await settle(tester);
    expect(find.text('1 · Current'), findsOneWidget);
    expect(find.text('4'), findsNothing);

    await tester.tap(find.text('5'));
    await settle(tester);
    await tester.tap(find.text('Cancel'));
    await settle(tester);
    expect(harness.host.commands, isEmpty);

    await tester.tap(find.text('5'));
    await settle(tester);
    await tester.tap(find.text('Go'));
    await settle(tester);
    expect(harness.host.commands.single['slideId'], 'slide-5');
    expect(find.text('Slide 5, 4 of 5 visible'), findsOneWidget);
    expect(find.text('Change slide'), findsNothing);
  });

  testWidgets('TC-F-009-02 countdown is local and shows overtime', (
    tester,
  ) async {
    final harness = await open(tester);
    expect(find.text('Elapsed 5:00'), findsOneWidget);
    await choose(tester, 'Countdown on this phone…');
    await tester.enterText(find.byType(TextField), '0');
    await tester.tap(find.text('Set'));
    await settle(tester);
    expect(find.text('Enter 1 to 600.'), findsOneWidget);
    await tester.enterText(find.byType(TextField), '4');
    await tester.tap(find.text('Set'));
    await settle(tester);
    expect(find.text('Overtime 1:00'), findsOneWidget);

    harness.clock.value = const Duration(seconds: 30);
    await tester.pump(const Duration(seconds: 1));
    await tester.pump();
    expect(find.text('Overtime 1:30'), findsOneWidget);
    expect(harness.host.commands, isEmpty);
  });

  testWidgets('TC-F-019-01 presenter controls the timer of all devices', (
    tester,
  ) async {
    final host = FakeHost()
      ..timerAnchor = 'attached_to_existing_show'
      ..sharedTimer = {
        'running': true,
        'elapsedMs': 300000,
        'minutes': null,
        'wasReset': false,
      };
    final harness = await open(
      tester,
      host: host,
      settings: const Settings(countdownMinutes: 10),
    );
    expect(find.text('Since attachment 5:00'), findsOneWidget);
    expect(find.text('Left 5:00'), findsOneWidget);

    await choose(tester, 'Countdown on all devices…');
    await tester.enterText(find.byType(TextField), '20');
    await tester.tap(find.text('Set'));
    await settle(tester);
    expect(find.text('Left 15:00'), findsOneWidget);

    await choose(tester, 'Pause timer');
    harness.clock.value = const Duration(minutes: 3);
    await tester.pump(const Duration(seconds: 1));
    await tester.pump();
    expect(find.text('Since attachment 5:00, paused'), findsOneWidget);

    await choose(tester, 'Reset timer…');
    await tester.tap(find.text('Cancel'));
    await settle(tester);
    expect(host.commands.last['action'], 'timer_pause');
    await choose(tester, 'Reset timer…');
    await tester.tap(find.text('Reset'));
    await settle(tester);
    expect(find.text('Elapsed 0:00, paused'), findsOneWidget);

    host.change(() => host.viewer = true);
    await settle(tester);
    expect(find.text('Left 20:00'), findsOneWidget);
    await tester.tap(find.byTooltip('Modes and options'));
    await settle(tester);
    expect(find.text('Resume timer'), findsNothing);
    expect(host.slide, 1);
  });

  testWidgets('TC-F-014-02 pointer follows the finger and ends on changes', (
    tester,
  ) async {
    final host = FakeHost()..canPoint = true;
    await open(tester, host: host);
    // Image decoding needs real time.
    await tester.runAsync(
      () => precacheImage(
        MemoryImage(tinyPng),
        tester.element(find.byType(Scaffold).first),
      ),
    );
    await choose(tester, 'Pointer…');
    await settle(tester);
    final surface = find.byType(FittedBox);
    // The square test image is centered in the taller surface.
    final area = tester.getRect(surface);
    final side = area.shortestSide;
    Offset at(double x, double y) =>
        area.center + Offset((x - 0.5) * side, (y - 0.5) * side);

    await tester.tapAt(at(0.5, -0.1));
    expect(host.pointer, isEmpty);

    final finger = await tester.startGesture(at(0.25, 0.5));
    await tester.pump();
    expect(host.pointer.single['x'], closeTo(0.25, 0.01));
    expect(find.text('The audience sees the pointer.'), findsOneWidget);
    await tester.pump(const Duration(milliseconds: 1100));
    expect(host.pointer, hasLength(3));

    host.change(() => host.slide = 2);
    await settle(tester);
    expect(host.pointer.last['active'], isFalse);
    final sent = host.pointer.length;
    await finger.moveTo(at(0.75, 0.5));
    await tester.pump(const Duration(seconds: 1));
    expect(host.pointer, hasLength(sent));
    await finger.up();

    final again = await tester.startGesture(at(0.5, 0.5));
    await tester.pump();
    expect(host.pointer.last['slideId'], 'slide-2');
    await again.up();
    await tester.pump();
    expect(host.pointer.last['active'], isFalse);
    host.change(() => host.viewer = true);
    await settle(tester);
    expect(find.text('The pointer is not available now.'), findsOneWidget);
    expect(host.commands, isEmpty);
  });

  testWidgets('TC-F-015-02 drawings wait for the computer and can be undone', (
    tester,
  ) async {
    final host = FakeHost()..canDraw = true;
    await open(tester, host: host, size: const Size(360, 640), textScale: 2);
    await tester.runAsync(
      () => precacheImage(
        MemoryImage(tinyPng),
        tester.element(find.byType(Scaffold).first),
      ),
    );
    await choose(tester, 'Draw…');
    await settle(tester);
    final center = tester.getCenter(find.byType(FittedBox));
    Future<void> line() async {
      final finger = await tester.startGesture(center);
      await finger.moveBy(const Offset(30, 10));
      await finger.up();
    }

    // The second stroke waits until the first one is answered.
    host.autoAnswer = false;
    await tester.tap(find.byTooltip('blue pen'));
    await settle(tester);
    await line();
    await line();
    await settle(tester);
    expect(host.commands.single['color'], 'blue');
    expect(find.text('Sending…'), findsOneWidget);
    host.autoAnswer = true;
    host.apply(host.commands.single);
    host.acknowledge(host.commands.single['requestId']! as String);
    await settle(tester);
    expect(find.text('Drawings on the slide: 2'), findsOneWidget);
    expect(host.commands, hasLength(2));

    await tester.tap(find.byTooltip('Undo last drawing'));
    await settle(tester);
    expect(find.text('Drawings on the slide: 1'), findsOneWidget);
    await tester.tap(find.byTooltip('Remove all drawings'));
    await settle(tester);
    expect(find.textContaining('Draw on the slide.'), findsOneWidget);

    host.change(() => host.blackout = true);
    await settle(tester);
    await line();
    await settle(tester);
    expect(host.commands, hasLength(4));
    expect(host.slide, 1);
  });

  testWidgets('TC-F-009-02 labels a show that was already running', (
    tester,
  ) async {
    await open(
      tester,
      host: FakeHost()..timerAnchor = 'attached_to_existing_show',
    );
    expect(find.text('Since attachment 5:00'), findsOneWidget);
  });

  testWidgets('TC-F-010-01 switching modes keeps the one pending command', (
    tester,
  ) async {
    final harness = await open(tester);
    harness.host.autoAnswer = false;
    await tester.tap(find.text('Next'));
    await tester.pump();
    for (final mode in ['Clicker mode', 'Teleprompter mode']) {
      await choose(tester, mode);
      expect(enabled(tester, 'Next'), isFalse);
    }
    final command = harness.host.commands.single;
    harness.host
      ..apply(command)
      ..acknowledge(command['requestId']! as String);
    await settle(tester);
    expect(enabled(tester, 'Next'), isTrue);
    expect(find.text('Slide 2, 2 of 5 visible'), findsOneWidget);
    expect(harness.host.connections, 1);
    expect(harness.settings.value.mode, PresentationMode.teleprompter);
  });

  testWidgets('TC-F-010-02 teleprompter explains disabled and empty notes', (
    tester,
  ) async {
    final harness = await open(
      tester,
      settings: const Settings(mode: PresentationMode.teleprompter),
      textScale: 2,
    );
    expect(find.textContaining('Notes are not shared'), findsOneWidget);
    expect(enabled(tester, 'Next'), isTrue);

    harness.host.notes = (_) async => '';
    harness.host.change(() => harness.host.notesShared = true);
    await settle(tester);
    expect(find.text('This slide has no notes.'), findsOneWidget);

    harness.host.notes = (_) async => 'Long synthetic notes. ' * 200;
    harness.host.change(() => harness.host.slide = 2);
    await settle(tester);
    expect(find.textContaining('Long synthetic notes.'), findsOneWidget);
    await tester.tap(find.byTooltip('Larger notes'));
    await settle(tester);
    expect(harness.settings.value.notesFontSize, 26);
  });

  for (final mode in PresentationMode.values) {
    for (final size in const [
      Size(360, 640),
      Size(740, 360),
      Size(900, 1200),
    ]) {
      testWidgets('TC-F-013-01 ${mode.name} fits $size with large text', (
        tester,
      ) async {
        final semantics = tester.ensureSemantics();
        final harness = await open(
          tester,
          host: FakeHost(slide: 2)
            ..notesShared = true
            ..timerAnchor = 'attached_to_existing_show',
          settings: Settings(mode: mode, countdownMinutes: 1),
          size: size,
          textScale: 2,
        );
        // An overflow fails the test on its own.
        expect(find.text('Next').hitTestable(), findsOneWidget);
        expect(find.text('Previous').hitTestable(), findsWidgets);
        await expectLater(tester, meetsGuideline(androidTapTargetGuideline));
        await expectLater(tester, meetsGuideline(labeledTapTargetGuideline));
        await expectLater(tester, meetsGuideline(textContrastGuideline));

        // The way back from a black screen must never need scrolling.
        harness.host.change(() => harness.host.blackout = true);
        await settle(tester);
        expect(find.byTooltip('Show slide').hitTestable(), findsOneWidget);
        expect(find.text('The screen is black').hitTestable(), findsOneWidget);
        await expectLater(tester, meetsGuideline(androidTapTargetGuideline));
        await expectLater(tester, meetsGuideline(labeledTapTargetGuideline));
        semantics.dispose();
      });
    }
  }

  testWidgets('TC-F-013-01 picker tiles are named for screen readers', (
    tester,
  ) async {
    final semantics = tester.ensureSemantics();
    await open(tester, textScale: 2);
    await tester.tap(find.byTooltip('Change slide'));
    await settle(tester);
    expect(find.bySemanticsLabel('Slide 1, Title 1, current'), findsOneWidget);
    expect(find.bySemanticsLabel('Slide 3'), findsOneWidget);
    semantics.dispose();
  });

  testWidgets('TC-F-013-02 rotation and a lost link keep the confirmed slide', (
    tester,
  ) async {
    final harness = await open(tester, host: FakeHost(slide: 3));
    harness.host.failure = const HostFailure(HostFailureKind.unreachable, 'x');
    harness.host.socket!.drop();
    await settle(tester);
    tester.view.physicalSize = const Size(800, 400);
    await settle(tester);
    expect(find.text('Slide 3, 3 of 5 visible'), findsOneWidget);
    expect(find.text('Reconnecting, not current'), findsOneWidget);
    expect(enabled(tester, 'Next'), isFalse);
    expect(enabled(tester, 'Previous'), isFalse);

    harness.host.failure = null;
    await settle(tester);
    expect(find.text('Connected'), findsOneWidget);
    expect(enabled(tester, 'Next'), isTrue);
  });
}
