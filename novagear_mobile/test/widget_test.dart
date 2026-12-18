import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:novagear_mobile/core/cart_storage.dart';
import 'package:novagear_mobile/core/token_storage.dart';
import 'package:novagear_mobile/main.dart';
import 'package:novagear_mobile/models/models.dart';
import 'package:novagear_mobile/providers/app_providers.dart';

class InMemoryCartStorage implements CartStorage {
  List<CartLine> _lines = [];

  @override
  Future<void> clearCart() async => _lines = [];

  @override
  Future<List<CartLine>> loadCart() async => _lines;

  @override
  Future<void> saveCart(List<CartLine> lines) async => _lines = List.of(lines);
}

class InMemoryTokenStorage implements TokenStorage {
  String? _access;
  String? _refresh;

  @override
  Future<void> clearTokens() async {
    _access = null;
    _refresh = null;
  }

  @override
  Future<String?> getAccessToken() async => _access;

  @override
  Future<String?> getRefreshToken() async => _refresh;

  @override
  Future<void> saveTokens({required String accessToken, required String refreshToken}) async {
    _access = accessToken;
    _refresh = refreshToken;
  }
}

void main() {
  test('ProductItem resolves NovaGear asset images by SKU and category', () {
    const pods = ProductItem(
      id: '1',
      categoryId: 'c1',
      categoryName: 'Audio',
      name: 'NovaPods Pro ANC',
      sku: 'NV-ANC-01',
      price: 299,
      stockQuantity: 10,
    );
    const mouse = ProductItem(
      id: '2',
      categoryId: 'c2',
      categoryName: 'Accessories',
      name: 'AeroGlide Carbon Mouse',
      sku: 'NV-MS-009',
      price: 129,
      stockQuantity: 5,
    );

    expect(pods.assetImage, 'assets/images/novapods-pro.jpg');
    expect(mouse.assetImage, 'assets/images/aeroglide-mouse.jpg');
  });

  test('GoogleConfig parses enabled and clientId from server JSON', () {
    final cfg = GoogleConfig.fromJson({
      'enabled': true,
      'clientId': '12345.apps.googleusercontent.com',
    });

    expect(cfg.enabled, isTrue);
    expect(cfg.clientId, '12345.apps.googleusercontent.com');
  });

  test('CartLine serializes and deserializes cleanly for local persistence', () {
    const line = CartLine(
      product: ProductItem(
        id: '1',
        categoryId: 'c1',
        categoryName: 'Audio',
        name: 'NovaPods Pro ANC',
        sku: 'NV-ANC-01',
        price: 299,
        stockQuantity: 10,
      ),
      quantity: 2,
    );

    final restored = CartLine.fromJson(line.toJson());
    expect(restored.product.sku, 'NV-ANC-01');
    expect(restored.quantity, 2);
    expect(restored.lineTotal, 598);
  });

  testWidgets('NovaGearApp renders storefront and adds product to cart', (tester) async {
    const sampleProducts = [
      ProductItem(
        id: '1',
        categoryId: 'c1',
        categoryName: 'Audio',
        name: 'NovaPods Pro ANC',
        sku: 'NV-ANC-01',
        price: 299,
        stockQuantity: 12,
      ),
      ProductItem(
        id: '2',
        categoryId: 'c2',
        categoryName: 'Keyboards',
        name: 'Keychron Q1 Pro',
        sku: 'NV-KB-002',
        price: 199,
        stockQuantity: 8,
      ),
    ];

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          tokenStorageProvider.overrideWithValue(InMemoryTokenStorage()),
          cartStorageProvider.overrideWithValue(InMemoryCartStorage()),
          healthProvider.overrideWith(
            (ref) async => const HealthStatus(
              status: 'Healthy',
              database: 'Healthy',
              redis: 'Healthy',
            ),
          ),
          categoriesProvider.overrideWith(
            (ref) async => const [
              CategoryItem(id: 'c1', name: 'Audio', slug: 'audio'),
              CategoryItem(id: 'c2', name: 'Keyboards', slug: 'keyboards'),
            ],
          ),
          productsProvider.overrideWith((ref) async => sampleProducts),
        ],
        child: const NovaGearApp(),
      ),
    );

    await tester.pumpAndSettle();

    expect(find.text('NovaGear'), findsOneWidget);
    expect(find.text('API + Redis'), findsOneWidget);
    expect(find.text('Keychron Q1 Pro'), findsOneWidget);
    expect(find.text('Cart (0)'), findsOneWidget);

    await tester.tap(find.text('Add to Cart').first);
    await tester.pump();

    expect(find.text('Cart (1)'), findsOneWidget);
  });
}
