import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../core/novagear_api.dart';
import '../providers/app_providers.dart';
import '../theme/novagear_theme.dart';

class CartScreen extends ConsumerStatefulWidget {
  final VoidCallback onRequireAuth;
  final VoidCallback onOrderPlaced;

  const CartScreen({
    super.key,
    required this.onRequireAuth,
    required this.onOrderPlaced,
  });

  @override
  ConsumerState<CartScreen> createState() => _CartScreenState();
}

class _CartScreenState extends ConsumerState<CartScreen> {
  bool _submitting = false;

  Future<void> _placeOrder() async {
    final user = ref.read(authProvider).value;
    if (user == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Please sign in first to place an order.'),
          backgroundColor: NovaGearColors.indigo,
        ),
      );
      widget.onRequireAuth();
      return;
    }

    final lines = ref.read(cartProvider);
    if (lines.isEmpty) return;

    setState(() => _submitting = true);
    try {
      final order = await ref.read(novaGearApiProvider).createOrder(lines);
      ref.read(cartProvider.notifier).clear();
      ref.invalidate(ordersProvider);
      ref.invalidate(productsProvider);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('Order ${order.orderNumber} confirmed!'),
            backgroundColor: NovaGearColors.emerald,
          ),
        );
        widget.onOrderPlaced();
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(extractApiError(e, 'Order failed')),
            backgroundColor: NovaGearColors.rose,
          ),
        );
      }
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final lines = ref.watch(cartProvider);
    final subtotal = lines.fold<double>(0, (sum, l) => sum + l.lineTotal);
    final count = lines.fold<int>(0, (sum, l) => sum + l.quantity);

    return ListView(
      padding: const EdgeInsets.fromLTRB(18, 12, 18, 24),
      children: [
        Row(
          mainAxisAlignment: MainAxisAlignment.spaceBetween,
          children: [
            const Text(
              'Your Cart',
              style: TextStyle(
                fontSize: 22,
                fontWeight: FontWeight.bold,
                color: NovaGearColors.textPrimary,
              ),
            ),
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
              decoration: BoxDecoration(
                color: NovaGearColors.indigo.withValues(alpha: 0.2),
                borderRadius: BorderRadius.circular(999),
              ),
              child: Text(
                '$count items',
                style: const TextStyle(
                  color: NovaGearColors.cyan,
                  fontSize: 12,
                  fontWeight: FontWeight.w600,
                ),
              ),
            ),
          ],
        ),
        const SizedBox(height: 16),

        if (lines.isEmpty)
          Container(
            padding: const EdgeInsets.all(28),
            decoration: BoxDecoration(
              color: NovaGearColors.bgCard,
              borderRadius: BorderRadius.circular(20),
              border: Border.all(color: NovaGearColors.borderCard),
            ),
            child: const Column(
              children: [
                Icon(Icons.shopping_bag_outlined, size: 40, color: NovaGearColors.textMuted),
                SizedBox(height: 10),
                Text(
                  'Your cart is empty',
                  style: TextStyle(color: NovaGearColors.textPrimary, fontWeight: FontWeight.bold),
                ),
                SizedBox(height: 4),
                Text(
                  'Add NovaGear hardware from the storefront.',
                  style: TextStyle(color: NovaGearColors.textMuted, fontSize: 12),
                ),
              ],
            ),
          )
        else ...[
          ...lines.map(
            (line) => Container(
              margin: const EdgeInsets.only(bottom: 12),
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: NovaGearColors.bgCard,
                borderRadius: BorderRadius.circular(18),
                border: Border.all(color: NovaGearColors.borderCard),
              ),
              child: Row(
                children: [
                  ClipRRect(
                    borderRadius: BorderRadius.circular(12),
                    child: Image.asset(
                      line.product.assetImage,
                      width: 68,
                      height: 68,
                      fit: BoxFit.cover,
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          line.product.name,
                          style: const TextStyle(
                            color: NovaGearColors.textPrimary,
                            fontSize: 14,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                        const SizedBox(height: 2),
                        Text(
                          line.product.sku,
                          style: const TextStyle(color: NovaGearColors.textMuted, fontSize: 11),
                        ),
                        const SizedBox(height: 4),
                        Text(
                          '\$${line.lineTotal.toStringAsFixed(2)}',
                          style: const TextStyle(
                            color: NovaGearColors.cyan,
                            fontSize: 14,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ],
                    ),
                  ),
                  Column(
                    children: [
                      _MiniStep(
                        label: '+',
                        filled: true,
                        onTap: () => ref
                            .read(cartProvider.notifier)
                            .updateQuantity(line.product.id, line.quantity + 1),
                      ),
                      Padding(
                        padding: const EdgeInsets.symmetric(vertical: 4),
                        child: Text(
                          '${line.quantity}',
                          style: const TextStyle(
                            color: NovaGearColors.textPrimary,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ),
                      _MiniStep(
                        label: '−',
                        filled: false,
                        onTap: () => ref
                            .read(cartProvider.notifier)
                            .updateQuantity(line.product.id, line.quantity - 1),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),

          const SizedBox(height: 6),
          // Outbox Notice
          Container(
            padding: const EdgeInsets.all(14),
            decoration: BoxDecoration(
              color: NovaGearColors.emerald.withValues(alpha: 0.1),
              borderRadius: BorderRadius.circular(16),
              border: Border.all(color: NovaGearColors.emerald.withValues(alpha: 0.4)),
            ),
            child: const Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'Transactional Outbox + Redis Cache',
                  style: TextStyle(
                    color: NovaGearColors.emerald,
                    fontSize: 12,
                    fontWeight: FontWeight.bold,
                  ),
                ),
                SizedBox(height: 3),
                Text(
                  'Stock reserved atomically via PostgreSQL xmin & Hangfire.',
                  style: TextStyle(color: NovaGearColors.textMuted, fontSize: 11),
                ),
              ],
            ),
          ),
          const SizedBox(height: 14),

          // Summary Card
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: NovaGearColors.bgCardGlass,
              borderRadius: BorderRadius.circular(18),
              border: Border.all(color: NovaGearColors.borderCard),
            ),
            child: Column(
              children: [
                _SummaryRow(label: 'Subtotal', value: '\$${subtotal.toStringAsFixed(2)}'),
                const SizedBox(height: 8),
                const _SummaryRow(label: 'Express Shipping', value: 'Free'),
                const SizedBox(height: 10),
                const Divider(color: NovaGearColors.borderCard),
                const SizedBox(height: 8),
                _SummaryRow(
                  label: 'Total',
                  value: '\$${subtotal.toStringAsFixed(2)}',
                  bold: true,
                ),
              ],
            ),
          ),
          const SizedBox(height: 16),

          SizedBox(
            width: double.infinity,
            child: ElevatedButton(
              onPressed: _submitting ? null : _placeOrder,
              style: ElevatedButton.styleFrom(
                backgroundColor: NovaGearColors.indigo,
                foregroundColor: Colors.white,
                padding: const EdgeInsets.symmetric(vertical: 15),
                shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
              ),
              child: _submitting
                  ? const SizedBox(
                      height: 18,
                      width: 18,
                      child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                    )
                  : Text(
                      'Place Order · \$${subtotal.toStringAsFixed(2)}',
                      style: const TextStyle(fontSize: 15, fontWeight: FontWeight.bold),
                    ),
            ),
          ),
        ],
      ],
    );
  }
}

class _MiniStep extends StatelessWidget {
  final String label;
  final bool filled;
  final VoidCallback onTap;

  const _MiniStep({required this.label, required this.filled, required this.onTap});

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 3),
        decoration: BoxDecoration(
          color: filled ? NovaGearColors.indigo : NovaGearColors.bgInput,
          borderRadius: BorderRadius.circular(999),
          border: filled ? null : Border.all(color: NovaGearColors.borderCard),
        ),
        child: Text(
          label,
          style: TextStyle(
            color: filled ? Colors.white : NovaGearColors.textMuted,
            fontWeight: FontWeight.bold,
          ),
        ),
      ),
    );
  }
}

class _SummaryRow extends StatelessWidget {
  final String label;
  final String value;
  final bool bold;

  const _SummaryRow({required this.label, required this.value, this.bold = false});

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisAlignment: MainAxisAlignment.spaceBetween,
      children: [
        Text(
          label,
          style: TextStyle(
            color: bold ? NovaGearColors.textPrimary : NovaGearColors.textMuted,
            fontSize: bold ? 15 : 13,
            fontWeight: bold ? FontWeight.bold : FontWeight.normal,
          ),
        ),
        Text(
          value,
          style: TextStyle(
            color: NovaGearColors.textPrimary,
            fontSize: bold ? 18 : 13,
            fontWeight: bold ? FontWeight.bold : FontWeight.w600,
          ),
        ),
      ],
    );
  }
}
