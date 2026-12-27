import 'slide_summary.dart';

/// Slides after the current one that load without waiting for the presenter to pause.
const slidesAhead = 3;

/// The most useful slide among those that [isMissing]: the current one, then everything after it,
/// then everything before it, nearest first. Null when nothing is missing.
SlideSummary? nextToLoad(
  List<SlideSummary> slides,
  int currentOrder,
  bool Function(SlideSummary slide) isMissing,
) {
  for (final slide in slides) {
    if (slide.order >= currentOrder && isMissing(slide)) {
      return slide;
    }
  }
  for (final slide in slides.reversed) {
    if (slide.order < currentOrder && isMissing(slide)) {
      return slide;
    }
  }
  return null;
}
