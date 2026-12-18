import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../models/models.dart';
import '../providers/app_providers.dart';
import '../theme/novagear_theme.dart';
import 'product_detail_screen.dart';

class HomeScreen extends ConsumerStatefulWidget {
  const HomeScreen({super.key});

  @override
  ConsumerState<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends ConsumerState<HomeScreen> {
  final _searchController = TextEditingController();

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final healthAsync = ref.watch(healthProvider);
    final categoriesAsync = ref.watch(categoriesProvider);
    final productsAsync = ref.watch(productsProvider);
    final filter = ref.watch(catalogFilterProvider);

    return RefreshIndicator(
      color: NovaGearColors.indigo,
      backgroundColor: NovaGearColors.bgCard,
      onRefresh: () async {
        ref.invalidate(healthProvider);
        ref.invalidate(categoriesProvider);
        ref.invalidate(productsProvider);
      },
      child: ListView(
        padding: const EdgeInsets.fromLTRB(18, 12, 18, 24),
        children: [
          // Top App Bar
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              const Text(
                'NovaGear',
                style: TextStyle(
                  fontSize: 22,
                  fontWeight: FontWeight.bold,
                  color: NovaGearColors.textPrimary,
                  letterSpacing: -0.5,
                ),
              ),
              _HealthPill(healthAsync: healthAsync),
            ],
          ),
          const SizedBox(height: 14),

          // Search Bar
          TextField(
            controller: _searchController,
            style: const TextStyle(color: NovaGearColors.textPrimary, fontSize: 13),
            onChanged: (val) => ref.read(catalogFilterProvider.notifier).setSearch(val),
            decoration: InputDecoration(
              hintText: 'Search NovaGear, SKU...',
              prefixIcon: const Icon(Icons.search, color: NovaGearColors.textMuted, size: 20),
              suffixIcon: _searchController.text.isNotEmpty
                  ? IconButton(
                      icon: const Icon(Icons.close, size: 18, color: NovaGearColors.textMuted),
                      onPressed: () {
                        _searchController.clear();
                        ref.read(catalogFilterProvider.notifier).setSearch('');
                      },
                    )
                  : null,
            ),
          ),
          const SizedBox(height: 16),

          // Featured Hero Card
          _FeaturedHeroCard(
            featured: productsAsync.value?.isNotEmpty == true ? productsAsync.value!.first : null,
            onAddToCart: (p) {
              ref.read(cartProvider.notifier).add(p);
              ScaffoldMessenger.of(context).showSnackBar(
                SnackBar(
                  content: Text('${p.name} added to cart'),
                  backgroundColor: NovaGearColors.indigo,
                  duration: const Duration(seconds: 2),
                ),
              );
            },
          ),
          const SizedBox(height: 16),

          // Category Filter Chips
          SizedBox(
            height: 36,
            child: ListView(
              scrollDirection: Axis.horizontal,
              children: [
                _CategoryChip(
                  label: 'All',
                  active: filter.categoryId == null,
                  onTap: () => ref.read(catalogFilterProvider.notifier).setCategory(null),
                ),
                const SizedBox(width: 8),
                ...categoriesAsync.value?.map(
                      (c) => Padding(
                        padding: const EdgeInsets.only(right: 8),
                        child: _CategoryChip(
                          label: c.name,
                          active: filter.categoryId == c.id,
                          onTap: () => ref.read(catalogFilterProvider.notifier).setCategory(c.id),
                        ),
                      ),
                    ) ??
                    [],
              ],
            ),
          ),
          const SizedBox(height: 16),

          // Product Grid
          productsAsync.when(
            loading: () => const Padding(
              padding: EdgeInsets.symmetric(vertical: 48),
              child: Center(child: CircularProgressIndicator(color: NovaGearColors.indigo)),
            ),
            error: (err, _) => _OfflineNotice(
              message: err.toString(),
              onRetry: () => ref.invalidate(productsProvider),
            ),
            data: (products) {
              if (products.isEmpty) {
                return const Padding(
                  padding: EdgeInsets.symmetric(vertical: 40),
                  child: Center(
                    child: Text(
                      'No products match your filter.',
                      style: TextStyle(color: NovaGearColors.textMuted),
                    ),
                  ),
                );
              }
              return GridView.builder(
                shrinkWrap: true,
                physics: const NeverScrollableScrollPhysics(),
                itemCount: products.length,
                gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                  crossAxisCount: 2,
                  mainAxisSpacing: 12,
                  crossAxisSpacing: 12,
                  childAspectRatio: 0.75,
                ),
                itemBuilder: (context, index) {
                  final product = products[index];
                  return _ProductCard(
                    product: product,
                    onTap: () => Navigator.of(context).push(
                      MaterialPageRoute(
                        builder: (_) => ProductDetailScreen(product: product),
                      ),
                    ),
                    onAdd: () {
                      ref.read(cartProvider.notifier).add(product);
                      ScaffoldMessenger.of(context).showSnackBar(
                        SnackBar(
                          content: Text('${product.name} added to cart'),
                          backgroundColor: NovaGearColors.indigo,
                          duration: const Duration(seconds: 2),
                        ),
                      );
                    },
                  );
                },
              );
            },
          ),
        ],
      ),
    );
  }
}

class _HealthPill extends StatelessWidget {
  final AsyncValue<HealthStatus?> healthAsync;
  const _HealthPill({required this.healthAsync});

  @override
  Widget build(BuildContext context) {
    final health = healthAsync.value;
    final online = health?.isHealthy ?? false;
    final color = online ? NovaGearColors.emerald : NovaGearColors.rose;
    final label = online ? 'API + Redis' : 'API Offline';

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
      decoration: BoxDecoration(
        color: color.withValues(alpha: 0.14),
        borderRadius: BorderRadius.circular(999),
        border: Border.all(color: color.withValues(alpha: 0.4)),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            width: 7,
            height: 7,
            decoration: BoxDecoration(color: color, shape: BoxShape.circle),
          ),
          const SizedBox(width: 6),
          Text(
            label,
            style: TextStyle(
              color: color,
              fontSize: 11,
              fontWeight: FontWeight.w600,
            ),
          ),
        ],
      ),
    );
  }
}

class _FeaturedHeroCard extends StatelessWidget {
  final ProductItem? featured;
  final void Function(ProductItem) onAddToCart;

  const _FeaturedHeroCard({required this.featured, required this.onAddToCart});

  @override
  Widget build(BuildContext context) {
    final title = featured?.name ?? 'NovaPods Pro ANC';
    final price = featured != null ? '\$${featured!.price.toStringAsFixed(2)}' : '\$299.00';
    final img = featured?.assetImage ?? 'assets/images/novapods-pro.jpg';

    return Container(
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        color: NovaGearColors.bgCardGlass.withValues(alpha: 0.92),
        borderRadius: BorderRadius.circular(20),
        border: Border.all(color: NovaGearColors.indigo.withValues(alpha: 0.5)),
      ),
      child: Row(
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                  decoration: BoxDecoration(
                    color: NovaGearColors.indigo.withValues(alpha: 0.22),
                    borderRadius: BorderRadius.circular(999),
                  ),
                  child: const Text(
                    'FEATURED',
                    style: TextStyle(
                      color: NovaGearColors.cyan,
                      fontSize: 10,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                ),
                const SizedBox(height: 8),
                Text(
                  title,
                  maxLines: 2,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(
                    fontSize: 16,
                    fontWeight: FontWeight.bold,
                    color: NovaGearColors.textPrimary,
                  ),
                ),
                const SizedBox(height: 4),
                Text(
                  '$price · Spatial Audio',
                  style: const TextStyle(fontSize: 12, color: NovaGearColors.textMuted),
                ),
                const SizedBox(height: 10),
                ElevatedButton(
                  onPressed: featured == null ? null : () => onAddToCart(featured!),
                  style: ElevatedButton.styleFrom(
                    backgroundColor: NovaGearColors.indigo,
                    foregroundColor: Colors.white,
                    padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(10)),
                    minimumSize: Size.zero,
                  ),
                  child: const Text('Add to Cart', style: TextStyle(fontSize: 12, fontWeight: FontWeight.w600)),
                ),
              ],
            ),
          ),
          const SizedBox(width: 12),
          ClipRRect(
            borderRadius: BorderRadius.circular(16),
            child: Image.asset(img, width: 112, height: 112, fit: BoxFit.cover),
          ),
        ],
      ),
    );
  }
}

class _CategoryChip extends StatelessWidget {
  final String label;
  final bool active;
  final VoidCallback onTap;

  const _CategoryChip({required this.label, required this.active, required this.onTap});

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 7),
        decoration: BoxDecoration(
          color: active ? NovaGearColors.indigo : NovaGearColors.bgCard,
          borderRadius: BorderRadius.circular(999),
          border: active ? null : Border.all(color: NovaGearColors.borderCard),
        ),
        child: Text(
          label,
          style: TextStyle(
            color: active ? Colors.white : NovaGearColors.textMuted,
            fontSize: 12,
            fontWeight: FontWeight.w600,
          ),
        ),
      ),
    );
  }
}

class _ProductCard extends StatelessWidget {
  final ProductItem product;
  final VoidCallback onTap;
  final VoidCallback onAdd;

  const _ProductCard({
    required this.product,
    required this.onTap,
    required this.onAdd,
  });

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.all(10),
        decoration: BoxDecoration(
          color: NovaGearColors.bgCard.withValues(alpha: 0.94),
          borderRadius: BorderRadius.circular(18),
          border: Border.all(color: NovaGearColors.borderCard),
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            ClipRRect(
              borderRadius: BorderRadius.circular(12),
              child: Image.asset(
                product.assetImage,
                height: 98,
                width: double.infinity,
                fit: BoxFit.cover,
              ),
            ),
            const SizedBox(height: 8),
            Text(
              product.categoryName.toUpperCase(),
              style: const TextStyle(
                color: NovaGearColors.cyan,
                fontSize: 10,
                fontWeight: FontWeight.w700,
              ),
            ),
            const SizedBox(height: 4),
            Text(
              product.name,
              maxLines: 2,
              overflow: TextOverflow.ellipsis,
              style: const TextStyle(
                color: NovaGearColors.textPrimary,
                fontSize: 13,
                fontWeight: FontWeight.bold,
              ),
            ),
            const Spacer(),
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Text(
                  '\$${product.price.toStringAsFixed(0)}',
                  style: const TextStyle(
                    color: NovaGearColors.textPrimary,
                    fontSize: 14,
                    fontWeight: FontWeight.bold,
                  ),
                ),
                GestureDetector(
                  onTap: product.stockQuantity > 0 ? onAdd : null,
                  child: Container(
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
                    decoration: BoxDecoration(
                      color: product.stockQuantity > 0
                          ? NovaGearColors.indigo
                          : NovaGearColors.bgInput,
                      borderRadius: BorderRadius.circular(9),
                    ),
                    child: const Text(
                      '+',
                      style: TextStyle(
                        color: Colors.white,
                        fontSize: 14,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _OfflineNotice extends StatelessWidget {
  final String message;
  final VoidCallback onRetry;
  const _OfflineNotice({required this.message, required this.onRetry});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: NovaGearColors.rose.withValues(alpha: 0.12),
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: NovaGearColors.rose.withValues(alpha: 0.4)),
      ),
      child: Column(
        children: [
          const Text(
            'Could not load catalog from .NET API',
            style: TextStyle(color: NovaGearColors.textPrimary, fontWeight: FontWeight.bold),
          ),
          const SizedBox(height: 6),
          Text(
            message,
            maxLines: 3,
            overflow: TextOverflow.ellipsis,
            textAlign: TextAlign.center,
            style: const TextStyle(color: NovaGearColors.textMuted, fontSize: 12),
          ),
          const SizedBox(height: 10),
          OutlinedButton(
            onPressed: onRetry,
            child: const Text('Retry'),
          ),
        ],
      ),
    );
  }
}
