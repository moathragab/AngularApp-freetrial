class HealthStatus {
  final String status;
  final String database;
  final String redis;

  const HealthStatus({
    required this.status,
    required this.database,
    required this.redis,
  });

  factory HealthStatus.fromJson(Map<String, dynamic> json) => HealthStatus(
        status: json['status']?.toString() ?? 'Unknown',
        database: json['database']?.toString() ?? 'Unknown',
        redis: json['redis']?.toString() ?? 'Unknown',
      );

  bool get isHealthy => status.toLowerCase() == 'healthy';
}

class CategoryItem {
  final String id;
  final String name;
  final String slug;

  const CategoryItem({
    required this.id,
    required this.name,
    required this.slug,
  });

  factory CategoryItem.fromJson(Map<String, dynamic> json) => CategoryItem(
        id: json['id'].toString(),
        name: json['name'].toString(),
        slug: json['slug'].toString(),
      );
}

class ProductItem {
  final String id;
  final String categoryId;
  final String categoryName;
  final String name;
  final String sku;
  final double price;
  final int stockQuantity;

  const ProductItem({
    required this.id,
    required this.categoryId,
    required this.categoryName,
    required this.name,
    required this.sku,
    required this.price,
    required this.stockQuantity,
  });

  factory ProductItem.fromJson(Map<String, dynamic> json) => ProductItem(
        id: json['id'].toString(),
        categoryId: json['categoryId'].toString(),
        categoryName: json['categoryName']?.toString() ?? '',
        name: json['name'].toString(),
        sku: json['sku'].toString(),
        price: (json['price'] as num).toDouble(),
        stockQuantity: (json['stockQuantity'] as num).toInt(),
      );

  Map<String, dynamic> toJson() => {
        'id': id,
        'categoryId': categoryId,
        'categoryName': categoryName,
        'name': name,
        'sku': sku,
        'price': price,
        'stockQuantity': stockQuantity,
      };

  String get assetImage {
    final s = sku.toUpperCase();
    final n = name.toLowerCase();
    final c = categoryName.toLowerCase();
    if (s == 'NV-ANC-01' || n.contains('novapods') || c.contains('audio')) {
      return 'assets/images/novapods-pro.jpg';
    }
    if (s == 'NV-KB-002' || n.contains('keychron') || c.contains('keyboard')) {
      return 'assets/images/keychron-q1.jpg';
    }
    if (s == 'NV-DP-004' || n.contains('studio display') || c.contains('display')) {
      return 'assets/images/studio-display.jpg';
    }
    if (s == 'NV-MS-009' || n.contains('aeroglide') || c.contains('accessor')) {
      return 'assets/images/aeroglide-mouse.jpg';
    }
    return 'assets/images/novapods-pro.jpg';
  }
}

class GoogleConfig {
  final bool enabled;
  final String? clientId;

  const GoogleConfig({required this.enabled, this.clientId});

  factory GoogleConfig.fromJson(Map<String, dynamic> json) => GoogleConfig(
        enabled: json['enabled'] == true,
        clientId: json['clientId']?.toString(),
      );
}

class AuthUser {
  final String id;
  final String email;
  final String fullName;
  final String role;
  final String? accessToken;
  final String? refreshToken;

  const AuthUser({
    required this.id,
    required this.email,
    required this.fullName,
    required this.role,
    this.accessToken,
    this.refreshToken,
  });

  factory AuthUser.fromJson(Map<String, dynamic> json) => AuthUser(
        id: json['id'].toString(),
        email: json['email'].toString(),
        fullName: json['fullName'].toString(),
        role: json['role']?.toString() ?? 'Customer',
        accessToken: json['accessToken']?.toString(),
        refreshToken: json['refreshToken']?.toString(),
      );
}

class OrderItemSummary {
  final String productId;
  final String productName;
  final int quantity;
  final double unitPrice;

  const OrderItemSummary({
    required this.productId,
    required this.productName,
    required this.quantity,
    required this.unitPrice,
  });

  factory OrderItemSummary.fromJson(Map<String, dynamic> json) => OrderItemSummary(
        productId: json['productId'].toString(),
        productName: json['productName'].toString(),
        quantity: (json['quantity'] as num).toInt(),
        unitPrice: (json['unitPrice'] as num).toDouble(),
      );
}

class OrderSummary {
  final String id;
  final String orderNumber;
  final String status;
  final double totalAmount;
  final DateTime createdAtUtc;
  final List<OrderItemSummary> items;

  const OrderSummary({
    required this.id,
    required this.orderNumber,
    required this.status,
    required this.totalAmount,
    required this.createdAtUtc,
    required this.items,
  });

  factory OrderSummary.fromJson(Map<String, dynamic> json) => OrderSummary(
        id: json['id'].toString(),
        orderNumber: json['orderNumber'].toString(),
        status: json['status'].toString(),
        totalAmount: (json['totalAmount'] as num).toDouble(),
        createdAtUtc: DateTime.parse(json['createdAtUtc'].toString()),
        items: (json['items'] as List<dynamic>? ?? [])
            .map((e) => OrderItemSummary.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class CartLine {
  final ProductItem product;
  final int quantity;

  const CartLine({required this.product, required this.quantity});

  double get lineTotal => product.price * quantity;

  CartLine copyWith({int? quantity}) =>
      CartLine(product: product, quantity: quantity ?? this.quantity);

  factory CartLine.fromJson(Map<String, dynamic> json) => CartLine(
        product: ProductItem.fromJson(json['product'] as Map<String, dynamic>),
        quantity: (json['quantity'] as num).toInt(),
      );

  Map<String, dynamic> toJson() => {
        'product': product.toJson(),
        'quantity': quantity,
      };
}
