import 'dart:io' show Platform;
import 'package:flutter/foundation.dart';

class ApiConfig {
  static const String _overrideBaseUrl = String.fromEnvironment('API_BASE_URL');

  static String get baseUrl {
    if (_overrideBaseUrl.isNotEmpty) {
      return _overrideBaseUrl;
    }
    if (!kIsWeb && Platform.isAndroid) {
      // Android Emulator maps host machine localhost to 10.0.2.2
      return 'https://10.0.2.2:7161';
    }
    return 'https://localhost:7161';
  }
}
