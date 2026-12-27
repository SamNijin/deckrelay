import 'dart:typed_data';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/host_failure.dart';
import '../../connection/application/connection_controller.dart';
import '../../session/application/session_controller.dart';
import '../data/slide_repository.dart';
import '../domain/preview_cache.dart';
import '../domain/slide_summary.dart';

const _offline = HostFailure(HostFailureKind.unreachable, 'Not connected.');

final slideRepositoryProvider = Provider<SlideRepository?>((ref) {
  final transport = ref.watch(hostTransportProvider);
  return transport == null ? null : SlideRepository(transport);
});

/// Images of the confirmed deck revision. Survives a lost link, so the last slide stays visible,
/// and is emptied when the host reports another session or the phone is unpaired. The app root watches it,
/// because a provider without listeners is paused and would purge late.
final previewCacheProvider = Provider<PreviewCache>((ref) {
  final cache = PreviewCache();
  ref.listen(
    sessionProvider.select(
      (view) => (view.state?.sessionId, view.state?.deckRevision ?? 0),
    ),
    (_, deck) => cache.retainOnly(deck.$1, deck.$2),
  );
  return cache;
});

/// Visible slides in order; empty when no slideshow runs.
final slideListProvider = FutureProvider<List<SlideSummary>>((ref) async {
  final deck = ref.watch(
    sessionProvider.select(
      (view) => (view.state?.sessionId, view.state?.deckRevision),
    ),
  );
  final repository = ref.watch(slideRepositoryProvider);
  if (deck case (
    final String sessionId,
    final int deckRevision,
  ) when repository != null) {
    return repository.slides(sessionId, deckRevision);
  }
  return const [];
}, retry: (_, _) => null);

/// An image that is already here is available at once, without a loading state in between.
final previewProvider = FutureProvider.autoDispose
    .family<Uint8List, PreviewKey>(
      (ref, key) => ref.watch(previewCacheProvider)[key] ?? _load(ref, key),
      retry: (_, _) => null,
    );

Future<Uint8List> _load(Ref ref, PreviewKey key) async {
  final cache = ref.watch(previewCacheProvider);
  // A failed image is requested again as soon as the link returns.
  final isLive = ref.watch(sessionProvider.select((view) => view.isLive));
  final repository = ref.watch(slideRepositoryProvider);
  if (!isLive || repository == null) {
    throw _offline;
  }
  final image = await repository.image(key);
  final state = ref.mounted ? ref.read(sessionProvider).state : null;
  if (state?.sessionId == key.sessionId &&
      state?.deckRevision == key.deckRevision) {
    cache[key] = image;
  }
  return image;
}
