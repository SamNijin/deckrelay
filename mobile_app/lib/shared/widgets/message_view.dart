import 'package:flutter/material.dart';

/// A centered explanation that scrolls when text is enlarged.
class MessageView extends StatelessWidget {
  const MessageView({
    required this.icon,
    required this.title,
    required this.message,
    this.showLogo = false,
    this.busy = false,
    this.actions = const [],
    super.key,
  });

  final IconData icon;

  /// Shows the app logo instead of [icon].
  final bool showLogo;
  final String title;
  final String message;
  final bool busy;
  final List<Widget> actions;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Center(
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(24),
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 480),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              if (showLogo)
                Image.asset(
                  'assets/images/logo.png',
                  width: 128,
                  height: 128,
                  excludeFromSemantics: true,
                )
              else
                Icon(icon, size: 56, color: theme.colorScheme.primary),
              const SizedBox(height: 16),
              Semantics(
                header: true,
                child: Text(
                  title,
                  style: theme.textTheme.headlineSmall,
                  textAlign: TextAlign.center,
                ),
              ),
              const SizedBox(height: 8),
              Semantics(
                liveRegion: true,
                child: Text(message, textAlign: TextAlign.center),
              ),
              if (busy) ...[
                const SizedBox(height: 24),
                const LinearProgressIndicator(semanticsLabel: 'Working'),
              ],
              for (final action in actions) ...[
                const SizedBox(height: 16),
                SizedBox(width: double.infinity, child: action),
              ],
            ],
          ),
        ),
      ),
    );
  }
}
