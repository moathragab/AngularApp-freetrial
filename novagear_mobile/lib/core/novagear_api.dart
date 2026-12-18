import 'package:dio/dio.dart';
import '../models/models.dart';
import 'api_client.dart';
import 'token_storage.dart';

class NovaGearApi {
  final ApiClient _client;
  final TokenStorage _storage;

  NovaGearApi(this._client, this._storage);

  Future<HealthStatus> getHealth() async {
    final res = await _client.dio.get<Map<String, dynamic>>('/api/health');
    return HealthStatus.fromJson(res.data ?? {});
  }

  Future<List<CategoryItem>> getCategories() async {
    final res = await _client.dio.get<List<dynamic>>('/api/catalog/categories');
    return (res.data ?? [])
        .map((e) => CategoryItem.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<List<ProductItem>> getProducts({
    String? categoryId,
    String? search,
  }) async {
    final res = await _client.dio.get<Map<String, dynamic>>(
      '/api/catalog/products',
      queryParameters: {
        if (categoryId != null && categoryId.isNotEmpty) 'categoryId': categoryId,
        if (search != null && search.trim().isNotEmpty) 'search': search.trim(),
        'page': 1,
        'pageSize': 20,
      },
    );
    final items = res.data?['items'] as List<dynamic>? ?? [];
    return items
        .map((e) => ProductItem.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<AuthUser?> getCurrentUser() async {
    final token = await _storage.getAccessToken();
    if (token == null || token.isEmpty) return null;
    try {
      final res = await _client.dio.get<Map<String, dynamic>>('/api/auth/me');
      return res.data == null ? null : AuthUser.fromJson(res.data!);
    } catch (_) {
      return null;
    }
  }

  Future<AuthUser> login({
    required String email,
    required String password,
  }) async {
    final res = await _client.dio.post<Map<String, dynamic>>(
      '/api/auth/login',
      data: {'email': email, 'password': password},
    );
    final user = AuthUser.fromJson(res.data!);
    if (user.accessToken != null && user.refreshToken != null) {
      await _storage.saveTokens(
        accessToken: user.accessToken!,
        refreshToken: user.refreshToken!,
      );
    }
    return user;
  }

  Future<GoogleConfig> getGoogleConfig() async {
    final res = await _client.dio.get<Map<String, dynamic>>('/api/auth/google-config');
    return GoogleConfig.fromJson(res.data ?? {});
  }

  Future<AuthUser> googleLogin(String idToken) async {
    final res = await _client.dio.post<Map<String, dynamic>>(
      '/api/auth/google',
      data: {'idToken': idToken},
    );
    final user = AuthUser.fromJson(res.data!);
    if (user.accessToken != null && user.refreshToken != null) {
      await _storage.saveTokens(
        accessToken: user.accessToken!,
        refreshToken: user.refreshToken!,
      );
    }
    return user;
  }

  Future<AuthUser> register({
    required String email,
    required String fullName,
    required String password,
  }) async {
    final res = await _client.dio.post<Map<String, dynamic>>(
      '/api/auth/register',
      data: {
        'email': email,
        'fullName': fullName,
        'password': password,
      },
    );
    final user = AuthUser.fromJson(res.data!);
    if (user.accessToken != null && user.refreshToken != null) {
      await _storage.saveTokens(
        accessToken: user.accessToken!,
        refreshToken: user.refreshToken!,
      );
    }
    return user;
  }

  Future<void> logout() async {
    final refresh = await _storage.getRefreshToken();
    try {
      await _client.dio.post<void>(
        '/api/auth/logout',
        data: refresh == null ? null : {'refreshToken': refresh},
      );
    } catch (_) {
      // Clear local tokens even if server is offline
    } finally {
      await _storage.clearTokens();
    }
  }

  Future<List<OrderSummary>> getOrders() async {
    final res = await _client.dio.get<List<dynamic>>('/api/orders');
    return (res.data ?? [])
        .map((e) => OrderSummary.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<OrderSummary> createOrder(List<CartLine> lines) async {
    final res = await _client.dio.post<Map<String, dynamic>>(
      '/api/orders',
      data: {
        'items': lines
            .map((l) => {
                  'productId': l.product.id,
                  'quantity': l.quantity,
                })
            .toList(),
      },
    );
    return OrderSummary.fromJson(res.data!);
  }

  Future<OrderSummary> cancelOrder(String orderId) async {
    final res = await _client.dio.post<Map<String, dynamic>>(
      '/api/orders/$orderId/cancel',
    );
    return OrderSummary.fromJson(res.data!);
  }
}

String extractApiError(Object error, [String fallback = 'Something went wrong']) {
  if (error is DioException) {
    final data = error.response?.data;
    if (data is Map<String, dynamic>) {
      final detail = data['detail']?.toString();
      final title = data['title']?.toString();
      if (detail != null && detail.isNotEmpty) return detail;
      if (title != null && title.isNotEmpty) return title;
    }
    if (error.type == DioExceptionType.connectionError ||
        error.type == DioExceptionType.connectionTimeout) {
      return 'Cannot reach NovaGear API. Make sure .NET server is running.';
    }
    return error.message ?? fallback;
  }
  return error.toString();
}
