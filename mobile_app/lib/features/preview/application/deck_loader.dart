import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/host_failure.dart';
import '../../session/application/session_controller.dart';
import '../data/slide_repository.dart';
import '../domain/load_order.dart';
import '../domain/preview_cache.dart';
import '../domain/slide_summary.dart';
import 'preview_providers.dart';

/// Loads all slide images in the background, so every slide appears at once when it is needed.
/// The app root watches it. It starts again for a new deck revision and when the link returns.
final deckLoaderProvider = Provider<void>((ref) {
  final (isReady, sessionId, deckRevision) = ref.watch(
    sessionProvider.select(
      (view) => (
        view.isLive && (view.state?.capabilities.preview ?? false),
        view.state?.sessionId,
        view.state?.deckRevision ?? 0,
      ),
    ),
  );
  final repository = ref.watch(slideRepositoryProvider);
  final cache = ref.watch(previewCacheProvider);
  if (!isReady || sessionId == null || repository == null) {
    return;
  }
  final loader = _DeckLoader(ref, repository, cache, sessionId, deckRevision);
  ref.onDispose(loader.stop);
  unawaited(loader.run());
});

class _DeckLoader {
  _DeckLoader(
    this._ref,
    this._repository,
    this._cache,
    this._sessionId,
    this._deckRevision,
  );

  /// Slides further away wait this long after a slide change, so that PowerPoint stays free while
  /// the presenter moves through several slides.
  static const _quietTime = Duration(seconds: 1);
  static const _retryDelay = Duration(seconds: 3);

  final Ref _ref;
  final SlideRepository _repository;
  final PreviewCache _cache;
  final String _sessionId;
  final int _deckRevision;

  final Set<String> _failed = {};
  Timer? _timer;
  bool _stopped = false;

  void stop() {
    _stopped = true;
    // Whoever waits for the timer is left behind on purpose: there is nothing more to do.
    _timer?.cancel();
  }

  Future<void> run() async {
    // The provider that owns this loader must finish building first.
    await Future<void>.value();
    final slides = await _slides();
    await _loadMissing(slides);
    if (!_stopped && _failed.isNotEmpty) {
      // PowerPoint can be busy for a moment, so failed slides get one more chance.
      await _wait(_retryDelay);
      _failed.clear();
      await _loadMissing(slides);
    }
  }

  Future<List<SlideSummary>> _slides() async {
    if (_stopped) {
      return const [];
    }
    if (_ref.read(slideListProvider).hasError) {
      _ref.invalidate(slideListProvider);
    }
    try {
      return await _ref.read(slideListProvider.future);
    } on HostFailure {
      return const [];
    }
  }

  Future<void> _loadMissing(List<SlideSummary> slides) async {
    var order = _currentOrder;
    while (!_stopped && !_cache.isNearlyFull) {
      final slide = nextToLoad(slides, _currentOrder, _isMissing);
      if (slide == null) {
        return;
      }
      final distance = slide.order - _currentOrder;
      if (order != _currentOrder && (distance < 0 || distance > slidesAhead)) {
        order = _currentOrder;
        await _wait(_quietTime);
        continue;
      }
      try {
        final key = _key(slide);
        final image = await _repository.image(key);
        if (!_stopped) {
          _cache[key] = image;
        }
      } on HostFailure {
        _failed.add(slide.slideId);
      }
    }
  }

  int get _currentOrder => _ref.read(sessionProvider).state?.currentOrder ?? 1;

  bool _isMissing(SlideSummary slide) =>
      !_failed.contains(slide.slideId) && !_cache.contains(_key(slide));

  PreviewKey _key(SlideSummary slide) => (
    sessionId: _sessionId,
    deckRevision: _deckRevision,
    slideId: slide.slideId,
  );

  Future<void> _wait(Duration duration) {
    final done = Completer<void>();
    _timer = Timer(duration, done.complete);
    return done.future;
  }
}
