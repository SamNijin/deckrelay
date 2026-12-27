import 'dart:async';
import 'dart:collection';
import 'dart:typed_data';

import '../../../core/network/host_failure.dart';
import '../../../core/network/host_transport.dart';
import '../domain/preview_cache.dart';
import '../domain/slide_summary.dart';

/// Loads slide metadata and images. At most [_maxParallelImages] images load at once, so a long
/// picker cannot crowd out the current slide.
class SlideRepository {
  SlideRepository(this._transport);

  static const _maxParallelImages = 3;

  final HostTransport _transport;
  final Queue<Completer<void>> _waiting = Queue();
  final Map<PreviewKey, Future<Uint8List>> _running = {};
  int _loading = 0;

  Future<List<SlideSummary>> slides(String sessionId, int deckRevision) async {
    final json = await _transport.getJson(
      '/api/v1/sessions/${Uri.encodeComponent(sessionId)}/slides',
    );
    if (json case {
      'deckRevision': final int revision,
      'slides': final List<Object?> slides,
    }) {
      if (revision != deckRevision) {
        throw const HostFailure(
          HostFailureKind.stale,
          'The slideshow has changed.',
        );
      }
      return slides.map(_summary).toList(growable: false);
    }
    throw _unreadable;
  }

  /// Two callers that need the same image at the same time share one download.
  Future<Uint8List> image(PreviewKey key) => _running[key] ??= _load(
    key,
  ).whenComplete(() => unawaited(_running.remove(key)));

  Future<Uint8List> _load(PreviewKey key) async {
    if (_loading >= _maxParallelImages) {
      final turn = Completer<void>();
      _waiting.add(turn);
      await turn.future;
    } else {
      _loading++;
    }
    try {
      return await _transport.getBytes(
        '/api/v1/sessions/${Uri.encodeComponent(key.sessionId)}'
        '/slides/${Uri.encodeComponent(key.slideId)}'
        '/image?rev=${key.deckRevision}',
      );
    } finally {
      if (_waiting.isEmpty) {
        _loading--;
      } else {
        _waiting.removeFirst().complete();
      }
    }
  }

  static const _unreadable = HostFailure(
    HostFailureKind.invalidResponse,
    'The computer sent an unreadable slide list.',
  );

  static SlideSummary _summary(Object? json) => switch (json) {
    {
      'slideId': final String slideId,
      'deckIndex': final int deckIndex,
      'order': final int order,
      'title': final String? title,
    } =>
      SlideSummary(
        slideId: slideId,
        deckIndex: deckIndex,
        order: order,
        title: title,
      ),
    _ => throw _unreadable,
  };
}
