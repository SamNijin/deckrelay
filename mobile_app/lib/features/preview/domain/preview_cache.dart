import 'dart:collection';
import 'dart:typed_data';

/// Identifies one image; a new deck revision never reuses an older image.
typedef PreviewKey = ({String sessionId, int deckRevision, String slideId});

/// Least-recently-used images, in memory only and bounded by size.
class PreviewCache {
  PreviewCache({this.maxBytes = 48 * 1024 * 1024});

  final int maxBytes;
  final LinkedHashMap<PreviewKey, Uint8List> _images = LinkedHashMap();
  int _bytes = 0;

  int get length => _images.length;

  /// Loading more in advance would push out images that are already here.
  bool get isNearlyFull => _bytes > maxBytes * 0.9;

  /// Unlike reading the image, this does not count as using it.
  bool contains(PreviewKey key) => _images.containsKey(key);

  Uint8List? operator [](PreviewKey key) {
    final image = _images.remove(key);
    if (image != null) {
      _images[key] = image;
    }
    return image;
  }

  void operator []=(PreviewKey key, Uint8List image) {
    _remove(key);
    _images[key] = image;
    _bytes += image.length;
    while (_bytes > maxBytes) {
      _remove(_images.keys.first);
    }
  }

  void retainOnly(String? sessionId, int deckRevision) {
    for (final key in _images.keys.toList()) {
      if (key.sessionId != sessionId || key.deckRevision != deckRevision) {
        _remove(key);
      }
    }
  }

  void _remove(PreviewKey key) => _bytes -= _images.remove(key)?.length ?? 0;
}
