import 'dart:convert';
import 'package:shared_preferences/shared_preferences.dart';
import '../models/models.dart';

abstract class CartStorage {
  Future<List<CartLine>> loadCart();
  Future<void> saveCart(List<CartLine> lines);
  Future<void> clearCart();
}

class SharedPreferencesCartStorage implements CartStorage {
  static const _cartKey = 'novagear_cart_lines_v1';

  @override
  Future<List<CartLine>> loadCart() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final raw = prefs.getString(_cartKey);
      if (raw == null || raw.isEmpty) return [];
      final decoded = jsonDecode(raw) as List<dynamic>;
      return decoded
          .map((e) => CartLine.fromJson(e as Map<String, dynamic>))
          .where((l) => l.quantity > 0)
          .toList();
    } catch (_) {
      return [];
    }
  }

  @override
  Future<void> saveCart(List<CartLine> lines) async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final encoded = jsonEncode(lines.map((l) => l.toJson()).toList());
      await prefs.setString(_cartKey, encoded);
    } catch (_) {
      // Ignore storage errors in non-initialized test bindings
    }
  }

  @override
  Future<void> clearCart() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      await prefs.remove(_cartKey);
    } catch (_) {
      // Ignore storage errors in non-initialized test bindings
    }
  }
}
