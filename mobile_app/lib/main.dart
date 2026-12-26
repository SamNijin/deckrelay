import 'package:flutter/foundation.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

import 'app/app.dart';
import 'app/composition/ports.dart';
import 'app/licenses.dart';
import 'features/settings/data/preferences_settings_store.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  LicenseRegistry.addLicense(bundledLicenses);
  final preferences = await SharedPreferences.getInstance();
  runApp(
    ProviderScope(
      overrides: [
        settingsStoreProvider.overrideWithValue(
          PreferencesSettingsStore(preferences),
        ),
      ],
      child: const DeckRelayApp(),
    ),
  );
}
