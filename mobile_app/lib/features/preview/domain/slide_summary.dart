/// One slide the presenter can jump to.
class SlideSummary {
  const SlideSummary({
    required this.slideId,
    required this.deckIndex,
    required this.order,
    this.title,
  });

  final String slideId;

  /// Slide number as PowerPoint shows it, counting hidden slides.
  final int deckIndex;

  /// Position among visible slides.
  final int order;
  final String? title;
}
