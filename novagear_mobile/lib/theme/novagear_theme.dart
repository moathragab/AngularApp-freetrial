import 'package:material_ui/material_ui.dart';

class NovaGearColors {
  static const bgPage = Color(0xFF070B14);
  static const bgCard = Color(0xFF111827);
  static const bgCardGlass = Color(0xFF161E30);
  static const bgInput = Color(0xFF0E1524);
  static const borderCard = Color(0x5938476B);
  static const indigo = Color(0xFF6366F1);
  static const cyan = Color(0xFF22D3EE);
  static const emerald = Color(0xFF10B981);
  static const rose = Color(0xFFF43F5E);
  static const textPrimary = Color(0xFFF8FAFC);
  static const textMuted = Color(0xFF94A3B8);
}

ThemeData buildNovaGearTheme() {
  return ThemeData(
    useMaterial3: true,
    brightness: Brightness.dark,
    scaffoldBackgroundColor: NovaGearColors.bgPage,
    colorScheme: const ColorScheme.dark(
      primary: NovaGearColors.indigo,
      secondary: NovaGearColors.cyan,
      surface: NovaGearColors.bgCard,
      error: NovaGearColors.rose,
    ),
    appBarTheme: const AppBarTheme(
      backgroundColor: Colors.transparent,
      elevation: 0,
      foregroundColor: NovaGearColors.textPrimary,
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: NovaGearColors.bgInput,
      hintStyle: const TextStyle(color: NovaGearColors.textMuted, fontSize: 13),
      contentPadding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
      border: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: const BorderSide(color: NovaGearColors.borderCard),
      ),
      enabledBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: const BorderSide(color: NovaGearColors.borderCard),
      ),
      focusedBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: const BorderSide(color: NovaGearColors.indigo, width: 1.5),
      ),
    ),
  );
}
