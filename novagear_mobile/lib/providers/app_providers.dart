import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:google_sign_in/google_sign_in.dart';
import '../core/api_client.dart';
import '../core/cart_storage.dart';
import '../core/novagear_api.dart';
import '../core/token_storage.dart';
import '../models/models.dart';

final tokenStorageProvider = Provider<TokenStorage>((ref) => SecureTokenStorage());

final cartStorageProvider = Provider<CartStorage>((ref) => SharedPreferencesCartStorage());

final apiClientProvider = Provider<ApiClient>(
  (ref) => ApiClient(ref.watch(tokenStorageProvider)),
);

final novaGearApiProvider = Provider<NovaGearApi>(
  (ref) => NovaGearApi(
    ref.watch(apiClientProvider),
    ref.watch(tokenStorageProvider),
  ),
);

class CartNotifier extends Notifier<List<CartLine>> {
  @override
  List<CartLine> build() {
    Future.microtask(_restoreCart);
    return [];
  }

  Future<void> _restoreCart() async {
    final saved = await ref.read(cartStorageProvider).loadCart();
    if (saved.isNotEmpty && state.isEmpty) {
      state = saved;
    }
  }

  void add(ProductItem product, {int quantity = 1}) {
    final idx = state.indexWhere((c) => c.product.id == product.id);
    if (idx == -1) {
      state = [...state, CartLine(product: product, quantity: quantity)];
    } else {
      final updated = [...state];
      updated[idx] = updated[idx].copyWith(quantity: updated[idx].quantity + quantity);
      state = updated;
    }
    ref.read(cartStorageProvider).saveCart(state);
  }

  void updateQuantity(String productId, int quantity) {
    if (quantity <= 0) {
      state = state.where((c) => c.product.id != productId).toList();
    } else {
      state = state
          .map((c) => c.product.id == productId ? c.copyWith(quantity: quantity) : c)
          .toList();
    }
    ref.read(cartStorageProvider).saveCart(state);
  }

  void clear() {
    state = [];
    ref.read(cartStorageProvider).clearCart();
  }
}

final cartProvider = NotifierProvider<CartNotifier, List<CartLine>>(CartNotifier.new);

class AuthNotifier extends Notifier<AsyncValue<AuthUser?>> {
  bool _googleInitialized = false;

  @override
  AsyncValue<AuthUser?> build() {
    Future.microtask(restoreSession);
    return const AsyncValue.loading();
  }

  Future<void> restoreSession() async {
    try {
      final user = await ref.read(novaGearApiProvider).getCurrentUser();
      state = AsyncValue.data(user);
    } catch (_) {
      state = const AsyncValue.data(null);
    }
  }

  Future<void> login(String email, String password) async {
    state = const AsyncValue.loading();
    try {
      final user = await ref.read(novaGearApiProvider).login(
            email: email,
            password: password,
          );
      state = AsyncValue.data(user);
    } catch (e, st) {
      state = AsyncValue.error(extractApiError(e, 'Sign in failed'), st);
    }
  }

  Future<void> register(String email, String fullName, String password) async {
    state = const AsyncValue.loading();
    try {
      final user = await ref.read(novaGearApiProvider).register(
            email: email,
            fullName: fullName,
            password: password,
          );
      state = AsyncValue.data(user);
    } catch (e, st) {
      state = AsyncValue.error(extractApiError(e, 'Registration failed'), st);
    }
  }

  Future<void> signInWithGoogle() async {
    state = const AsyncValue.loading();
    try {
      final api = ref.read(novaGearApiProvider);
      final config = await api.getGoogleConfig();
      if (!config.enabled || config.clientId == null || config.clientId!.isEmpty) {
        throw Exception('Google Sign-In is not configured on the server.');
      }

      if (!_googleInitialized) {
        await GoogleSignIn.instance.initialize(serverClientId: config.clientId);
        _googleInitialized = true;
      }

      final account = await GoogleSignIn.instance.authenticate();
      final idToken = account.authentication.idToken;
      if (idToken == null || idToken.isEmpty) {
        throw Exception('Google did not return an ID token.');
      }

      final user = await api.googleLogin(idToken);
      state = AsyncValue.data(user);
    } on GoogleSignInException catch (e, st) {
      if (e.code == GoogleSignInExceptionCode.canceled) {
        state = const AsyncValue.data(null);
        return;
      }
      state = AsyncValue.error('Google Sign-In failed: ${e.description ?? e.code.name}', st);
    } catch (e, st) {
      state = AsyncValue.error(extractApiError(e, 'Google Sign-In failed'), st);
    }
  }

  Future<void> logout() async {
    try {
      if (_googleInitialized) {
        await GoogleSignIn.instance.signOut();
      }
    } catch (_) {
      // Ignore Google sign-out errors on logout
    }
    await ref.read(novaGearApiProvider).logout();
    state = const AsyncValue.data(null);
  }
}

final authProvider = NotifierProvider<AuthNotifier, AsyncValue<AuthUser?>>(AuthNotifier.new);

final googleConfigProvider = FutureProvider<GoogleConfig?>((ref) async {
  try {
    return await ref.read(novaGearApiProvider).getGoogleConfig();
  } catch (_) {
    return null;
  }
});

final healthProvider = FutureProvider<HealthStatus?>((ref) async {
  try {
    return await ref.read(novaGearApiProvider).getHealth();
  } catch (_) {
    return null;
  }
});

final categoriesProvider = FutureProvider<List<CategoryItem>>((ref) async {
  return ref.read(novaGearApiProvider).getCategories();
});

class CatalogFilter {
  final String? categoryId;
  final String search;

  const CatalogFilter({this.categoryId, this.search = ''});

  CatalogFilter copyWith({String? categoryId, bool clearCategory = false, String? search}) =>
      CatalogFilter(
        categoryId: clearCategory ? null : (categoryId ?? this.categoryId),
        search: search ?? this.search,
      );
}

class CatalogFilterNotifier extends Notifier<CatalogFilter> {
  @override
  CatalogFilter build() => const CatalogFilter();

  void setCategory(String? categoryId) {
    state = categoryId == null
        ? state.copyWith(clearCategory: true)
        : state.copyWith(categoryId: categoryId);
  }

  void setSearch(String search) {
    state = state.copyWith(search: search);
  }
}

final catalogFilterProvider =
    NotifierProvider<CatalogFilterNotifier, CatalogFilter>(CatalogFilterNotifier.new);

final productsProvider = FutureProvider<List<ProductItem>>((ref) async {
  final filter = ref.watch(catalogFilterProvider);
  return ref.read(novaGearApiProvider).getProducts(
        categoryId: filter.categoryId,
        search: filter.search,
      );
});

final ordersProvider = FutureProvider<List<OrderSummary>>((ref) async {
  final user = ref.watch(authProvider).value;
  if (user == null) return [];
  return ref.read(novaGearApiProvider).getOrders();
});
