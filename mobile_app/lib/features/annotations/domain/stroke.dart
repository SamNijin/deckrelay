enum StrokeColor { red, blue, green, yellow }

enum StrokeWidth { thin, thick }

/// Shares of the slide's width and height, from 0 to 1.
typedef SlidePlace = ({double x, double y});

/// One line drawn above the slide.
class Stroke {
  const Stroke({
    required this.color,
    required this.width,
    required this.places,
  });

  /// The host refuses longer strokes.
  static const maxPlaces = 200;
  static const _minDistance = 0.003;

  final StrokeColor color;
  final StrokeWidth width;
  final List<SlidePlace> places;

  /// Adds a place, kept on the slide. Skips tiny steps, and halves the detail of a long line
  /// instead of cutting it off.
  Stroke extendedTo(double x, double y) {
    final place = (x: x.clamp(0.0, 1.0), y: y.clamp(0.0, 1.0));
    final last = places.last;
    if ((place.x - last.x).abs() < _minDistance &&
        (place.y - last.y).abs() < _minDistance) {
      return this;
    }
    final kept = places.length < maxPlaces
        ? places
        : [
            for (var index = 0; index < places.length; index += 2)
              places[index],
          ];
    return Stroke(color: color, width: width, places: [...kept, place]);
  }

  /// Coordinates as x, y, x, y. Four decimals are finer than a pixel and keep the message small.
  List<double> get points => [
    for (final place in places) ...[_round(place.x), _round(place.y)],
  ];

  static double _round(double value) => (value * 10000).round() / 10000;
}
