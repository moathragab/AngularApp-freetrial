import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../models/models.dart';
import '../providers/app_providers.dart';
import '../theme/novagear_theme.dart';

class ProductDetailScreen extends ConsumerStatefulWidget {
  final ProductItem product;
  const ProductDetailScreen({super.key, required this.product});

  @override
  ConsumerState<ProductDetailScreen> createState() => _ProductDetailScreenState();
}

class _ProductDetailScreenState extends ConsumerState<ProductDetailScreen> {
  int _qty = 1;

  @override
  Widget build(BuildContext context) {
    final p = widget.product;
    final inStock = p.stockQuantity > 0;
    final stockColor = inStock ? NovaGearColors.emerald : NovaGearColors.rose;

    return Scaffold(
      backgroundColor: NovaGearColors.bgPage,
      body: SafeArea(
        child: Column(
          children: [
            // Header
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 10),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  _HeaderPill(
                    label: '← Back',
                    onTap: () => Navigator.of(context).pop(),
                  ),
                  Text(
                    p.sku,
                    style: const TextStyle(
                      color: NovaGearColors.textMuted,
                      fontSize: 12,
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                  _HeaderPill(
                    label: '♥',
                    textColor: NovaGearColors.rose,
                    onTap: () {},
                  ),
                ],
              ),
            ),

            Expanded(
              child: ListView(
                padding: const EdgeInsets.symmetric(horizontal: 18),
                children: [
                  // Hero Image Frame
                  Container(
                    padding: const EdgeInsets.all(12),
                    decoration: BoxDecoration(
                      color: NovaGearColors.bgCard,
                      borderRadius: BorderRadius.circular(24),
                      border: Border.all(color: NovaGearColors.borderCard),
                    ),
                    child: Column(
                      children: [
                        ClipRRect(
                          borderRadius: BorderRadius.circular(16),
                          child: Image.asset(
                            p.assetImage,
                            height: 220,
                            width: double.infinity,
                            fit: BoxFit.cover,
                          ),
                        ),
                        const SizedBox(height: 10),
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            Container(
                              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
                              decoration: BoxDecoration(
                                color: stockColor.withValues(alpha: 0.15),
                                borderRadius: BorderRadius.circular(999),
                                border: Border.all(color: stockColor.withValues(alpha: 0.4)),
                              ),
                              child: Text(
                                inStock ? 'In Stock: ${p.stockQuantity}' : 'Out of Stock',
                                style: TextStyle(
                                  color: stockColor,
                                  fontSize: 11,
                                  fontWeight: FontWeight.w600,
                                ),
                              ),
                            ),
                            const Text(
                              '4.9 ★ (128 reviews)',
                              style: TextStyle(
                                color: NovaGearColors.textMuted,
                                fontSize: 12,
                                fontWeight: FontWeight.w500,
                              ),
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                  const SizedBox(height: 16),

                  Text(
                    p.name,
                    style: const TextStyle(
                      fontSize: 24,
                      fontWeight: FontWeight.bold,
                      color: NovaGearColors.textPrimary,
                    ),
                  ),
                  const SizedBox(height: 6),
                  Text(
                    'Precision-engineered ${p.categoryName.toLowerCase()} hardware backed by NovaGear warranty and instant PostgreSQL inventory reservation.',
                    style: const TextStyle(color: NovaGearColors.textMuted, fontSize: 13),
                  ),
                  const SizedBox(height: 16),

                  // 3 Spec Cards
                  Row(
                    children: const [
                      Expanded(child: _SpecCard(value: 'Pro Grade', label: 'Build')),
                      SizedBox(width: 10),
                      Expanded(child: _SpecCard(value: '2-Year', label: 'Warranty')),
                      SizedBox(width: 10),
                      Expanded(child: _SpecCard(value: 'Express', label: 'Dispatch')),
                    ],
                  ),
                  const SizedBox(height: 16),

                  // Quantity Card
                  Container(
                    padding: const EdgeInsets.all(14),
                    decoration: BoxDecoration(
                      color: NovaGearColors.bgCardGlass,
                      borderRadius: BorderRadius.circular(18),
                      border: Border.all(color: NovaGearColors.borderCard),
                    ),
                    child: Row(
                      mainAxisAlignment: MainAxisAlignment.spaceBetween,
                      children: [
                        const Text(
                          'Quantity',
                          style: TextStyle(
                            color: NovaGearColors.textPrimary,
                            fontSize: 14,
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                        Row(
                          children: [
                            _StepButton(
                              label: '−',
                              filled: false,
                              onTap: _qty > 1 ? () => setState(() => _qty--) : null,
                            ),
                            Padding(
                              padding: const EdgeInsets.symmetric(horizontal: 14),
                              child: Text(
                                '$_qty',
                                style: const TextStyle(
                                  color: NovaGearColors.textPrimary,
                                  fontSize: 15,
                                  fontWeight: FontWeight.bold,
                                ),
                              ),
                            ),
                            _StepButton(
                              label: '+',
                              filled: true,
                              onTap: _qty < p.stockQuantity ? () => setState(() => _qty++) : null,
                            ),
                          ],
                        ),
                      ],
                    ),
                  ),
                  const SizedBox(height: 18),
                ],
              ),
            ),

            // Sticky Bottom Bar
            Container(
              margin: const EdgeInsets.fromLTRB(18, 6, 18, 14),
              padding: const EdgeInsets.all(14),
              decoration: BoxDecoration(
                color: NovaGearColors.bgCard,
                borderRadius: BorderRadius.circular(20),
                border: Border.all(color: NovaGearColors.indigo.withValues(alpha: 0.45)),
              ),
              child: Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text(
                        'Total Price',
                        style: TextStyle(color: NovaGearColors.textMuted, fontSize: 11),
                      ),
                      Text(
                        '\$${(p.price * _qty).toStringAsFixed(2)}',
                        style: const TextStyle(
                          color: NovaGearColors.textPrimary,
                          fontSize: 20,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                    ],
                  ),
                  ElevatedButton(
                    onPressed: inStock
                        ? () {
                            ref.read(cartProvider.notifier).add(p, quantity: _qty);
                            Navigator.of(context).pop();
                            ScaffoldMessenger.of(context).showSnackBar(
                              SnackBar(
                                content: Text('Added $_qty × ${p.name} to cart'),
                                backgroundColor: NovaGearColors.indigo,
                              ),
                            );
                          }
                        : null,
                    style: ElevatedButton.styleFrom(
                      backgroundColor: NovaGearColors.indigo,
                      foregroundColor: Colors.white,
                      padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 14),
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
                    ),
                    child: const Text('Add to Cart', style: TextStyle(fontWeight: FontWeight.bold)),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _HeaderPill extends StatelessWidget {
  final String label;
  final Color textColor;
  final VoidCallback onTap;

  const _HeaderPill({
    required this.label,
    this.textColor = NovaGearColors.textPrimary,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
        decoration: BoxDecoration(
          color: NovaGearColors.bgCard,
          borderRadius: BorderRadius.circular(999),
          border: Border.all(color: NovaGearColors.borderCard),
        ),
        child: Text(
          label,
          style: TextStyle(color: textColor, fontSize: 12, fontWeight: FontWeight.w600),
        ),
      ),
    );
  }
}

class _SpecCard extends StatelessWidget {
  final String value;
  final String label;
  const _SpecCard({required this.value, required this.label});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 8),
      decoration: BoxDecoration(
        color: NovaGearColors.bgCard,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: NovaGearColors.borderCard),
      ),
      child: Column(
        children: [
          Text(
            value,
            style: const TextStyle(
              color: NovaGearColors.cyan,
              fontSize: 14,
              fontWeight: FontWeight.bold,
            ),
          ),
          const SizedBox(height: 3),
          Text(label, style: const TextStyle(color: NovaGearColors.textMuted, fontSize: 11)),
        ],
      ),
    );
  }
}

class _StepButton extends StatelessWidget {
  final String label;
  final bool filled;
  final VoidCallback? onTap;

  const _StepButton({required this.label, required this.filled, this.onTap});

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
        decoration: BoxDecoration(
          color: filled ? NovaGearColors.indigo : NovaGearColors.bgInput,
          borderRadius: BorderRadius.circular(999),
          border: filled ? null : Border.all(color: NovaGearColors.borderCard),
        ),
        child: Text(
          label,
          style: const TextStyle(color: Colors.white, fontWeight: FontWeight.bold),
        ),
      ),
    );
  }
}
