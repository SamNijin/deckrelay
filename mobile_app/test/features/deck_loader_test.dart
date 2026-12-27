import 'dart:async';
import 'dart:typed_data';

import 'package:deckrelay/core/network/host_failure.dart';
import 'package:deckrelay/features/preview/application/deck_loader.dart';
import 'package:deckrelay/features/preview/application/preview_providers.dart';
import 'package:deckrelay/features/preview/domain/load_order.dart';
import 'package:deckrelay/features/preview/domain/preview_cache.dart';
import 'package:deckrelay/features/preview/domain/slide_summary.dart';
import 'package:deckrelay/features/session/application/session_controller.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_host.dart';
import '../support/harness.dart';

/// Lets tests hold back or fail single images.
class _ImageHost extends FakeHost {
  _ImageHost({super.slide});

  final Map<String, Completer<void>> held = {};
  final Set<String> failing = {};

  List<String> get images => [
    for (final path in requests)
      if (path.contains('/image')) _slide(path),
  ];

  static String _slide(String path) =>
      RegExp(r'slides/(.+)/image').firstMatch(path)!.group(1)!;

  @override
  Future<Uint8List> getBytes(String path) async {
    final image = await super.getBytes(path);
    await held[_slide(path)]?.future;
    if (failing.contains(_slide(path))) {
      throw const HostFailure(HostFailureKind.unreachable, 'busy');
    }
    return image;
  }
}

void main() {
  late ProviderContainer container;

  Future<void> settle() =>
      Future<void>.delayed(const Duration(milliseconds: 40));

  Future<void> start(FakeHost host) async {
    container = ProviderContainer(overrides: Harness(host: host).overrides);
    addTearDown(container.dispose);
    container
      ..listen(sessionProvider, (_, _) {})
      ..listen(previewCacheProvider, (_, _) {})
      ..listen(deckLoaderProvider, (_, _) {});
    await settle();
  }

  PreviewKey key(int slide, {int deckRevision = 1}) =>
      (sessionId: 's-1', deckRevision: deckRevision, slideId: 'slide-$slide');

  test('TC-F-005-07 loads the whole deck, current slide first', () async {
    final host = _ImageHost(slide: 3);
    await start(host);
    expect(host.images, [
      'slide-3',
      'slide-5',
      'slide-6',
      'slide-2',
      'slide-1',
    ]);
    expect(container.read(previewCacheProvider).length, 5);
  });

  test('TC-F-005-07 shows a loaded slide at once, without a request', () async {
    final host = _ImageHost();
    await start(host);
    final image = container.listen(previewProvider(key(6)), (_, _) {});
    expect(image.read().value, tinyPng);
    expect(host.images, hasLength(5));
  });

  test('TC-F-005-07 shares a download with the visible slide', () async {
    final host = _ImageHost()..held['slide-1'] = Completer();
    await start(host);
    final image = container.listen(previewProvider(key(1)), (_, _) {});
    await settle();
    host.held['slide-1']!.complete();
    await settle();
    expect(image.read().value, tinyPng);
    expect(host.images.where((slide) => slide == 'slide-1'), hasLength(1));
  });

  test('TC-F-005-07 a failing slide does not stop the others', () async {
    final host = _ImageHost()..failing.add('slide-2');
    await start(host);
    expect(host.images, hasLength(5));
    expect(container.read(previewCacheProvider).length, 4);
    expect(container.read(previewCacheProvider).contains(key(2)), isFalse);
  });

  test('TC-F-005-07 loads again for a changed deck', () async {
    final host = _ImageHost();
    await start(host);
    host.change(() => host.deckRevision = 2);
    await settle();
    final cache = container.read(previewCacheProvider);
    expect(cache.length, 5);
    expect(cache.contains(key(1, deckRevision: 2)), isTrue);
  });

  test('TC-F-005-07 continues when the link returns', () async {
    final host = _ImageHost()..held['slide-2'] = Completer();
    await start(host);
    host.failure = const HostFailure(HostFailureKind.unreachable, 'offline');
    host.socket!.drop();
    host.held.remove('slide-2')!.complete();
    await settle();
    expect(container.read(previewCacheProvider).length, lessThan(5));
    host.failure = null;
    await settle();
    expect(container.read(previewCacheProvider).length, 5);
  });

  test('TC-F-005-07 stops before it pushes images out', () {
    final cache = PreviewCache(maxBytes: 10);
    cache[key(1)] = Uint8List(9);
    expect(cache.isNearlyFull, isFalse);
    cache[key(2)] = Uint8List(1);
    expect(cache.isNearlyFull, isTrue);
    expect(cache.length, 2);
  });

  test('TC-F-005-07 has nothing to load when nothing is missing', () {
    const slides = [SlideSummary(slideId: 'a', deckIndex: 1, order: 1)];
    expect(nextToLoad(slides, 1, (_) => false), isNull);
  });
}
