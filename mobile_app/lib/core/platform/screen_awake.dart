import 'package:wakelock_plus/wakelock_plus.dart';

abstract interface class ScreenAwake {
  Future<void> set({required bool enabled});
}

class WakelockScreenAwake implements ScreenAwake {
  const WakelockScreenAwake();

  @override
  Future<void> set({required bool enabled}) =>
      WakelockPlus.toggle(enable: enabled);
}
