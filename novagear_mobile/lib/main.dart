import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'screens/main_shell.dart';
import 'theme/novagear_theme.dart';

void main() {
  runApp(const ProviderScope(child: NovaGearApp()));
}

class NovaGearApp extends StatelessWidget {
  const NovaGearApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'NovaGear Store',
      debugShowCheckedModeBanner: false,
      theme: buildNovaGearTheme(),
      home: const MainShell(),
    );
  }
}
