import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../core/novagear_api.dart';
import '../models/models.dart';
import '../providers/app_providers.dart';
import '../theme/novagear_theme.dart';

class OrdersAuthScreen extends ConsumerStatefulWidget {
  const OrdersAuthScreen({super.key});

  @override
  ConsumerState<OrdersAuthScreen> createState() => _OrdersAuthScreenState();
}

class _OrdersAuthScreenState extends ConsumerState<OrdersAuthScreen> {
  final _emailCtrl = TextEditingController();
  final _nameCtrl = TextEditingController();
  final _passwordCtrl = TextEditingController();
  bool _isRegister = false;

  @override
  void dispose() {
    _emailCtrl.dispose();
    _nameCtrl.dispose();
    _passwordCtrl.dispose();
    super.dispose();
  }

  Future<void> _submitAuth() async {
    final email = _emailCtrl.text.trim();
    final pass = _passwordCtrl.text;
    if (email.isEmpty || pass.isEmpty) return;

    if (_isRegister) {
      await ref.read(authProvider.notifier).register(
            email,
            _nameCtrl.text.trim().isEmpty ? email : _nameCtrl.text.trim(),
            pass,
          );
    } else {
      await ref.read(authProvider.notifier).login(email, pass);
    }
  }

  Future<void> _cancelOrder(String orderId) async {
    try {
      await ref.read(novaGearApiProvider).cancelOrder(orderId);
      ref.invalidate(ordersProvider);
      ref.invalidate(productsProvider);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Order cancelled and stock restored.'),
            backgroundColor: NovaGearColors.emerald,
          ),
        );
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(extractApiError(e, 'Cancel failed')),
            backgroundColor: NovaGearColors.rose,
          ),
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final authAsync = ref.watch(authProvider);
    final googleConfigAsync = ref.watch(googleConfigProvider);
    final ordersAsync = ref.watch(ordersProvider);
    final user = authAsync.value;
    final googleEnabled = googleConfigAsync.value?.enabled ?? false;

    return RefreshIndicator(
      color: NovaGearColors.indigo,
      backgroundColor: NovaGearColors.bgCard,
      onRefresh: () async {
        ref.invalidate(ordersProvider);
      },
      child: ListView(
        padding: const EdgeInsets.fromLTRB(18, 12, 18, 24),
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              const Text(
                'Orders & Auth',
                style: TextStyle(
                  fontSize: 22,
                  fontWeight: FontWeight.bold,
                  color: NovaGearColors.textPrimary,
                ),
              ),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                decoration: BoxDecoration(
                  color: NovaGearColors.cyan.withValues(alpha: 0.14),
                  borderRadius: BorderRadius.circular(999),
                  border: Border.all(color: NovaGearColors.cyan.withValues(alpha: 0.4)),
                ),
                child: const Text(
                  'Bearer Token',
                  style: TextStyle(
                    color: NovaGearColors.cyan,
                    fontSize: 11,
                    fontWeight: FontWeight.w600,
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 16),

          if (user != null)
            _ProfileCard(
              user: user,
              onLogout: () => ref.read(authProvider.notifier).logout(),
            )
          else
            _AuthFormCard(
              isRegister: _isRegister,
              loading: authAsync.isLoading,
              googleEnabled: googleEnabled,
              errorText: authAsync.hasError ? authAsync.error.toString() : null,
              emailCtrl: _emailCtrl,
              nameCtrl: _nameCtrl,
              passwordCtrl: _passwordCtrl,
              onToggleMode: () => setState(() => _isRegister = !_isRegister),
              onGoogleSignIn: () => ref.read(authProvider.notifier).signInWithGoogle(),
              onFillDevAdmin: kDebugMode
                  ? () {
                      _emailCtrl.text = 'admin@local.dev';
                      _passwordCtrl.text = 'Admin123!';
                    }
                  : null,
              onSubmit: _submitAuth,
            ),

          const SizedBox(height: 20),
          const Text(
            'Recent Orders',
            style: TextStyle(
              fontSize: 16,
              fontWeight: FontWeight.bold,
              color: NovaGearColors.textPrimary,
            ),
          ),
          const SizedBox(height: 10),

          if (user == null)
            Container(
              padding: const EdgeInsets.all(20),
              decoration: BoxDecoration(
                color: NovaGearColors.bgCard,
                borderRadius: BorderRadius.circular(18),
                border: Border.all(color: NovaGearColors.borderCard),
              ),
              child: const Text(
                'Sign in above to view and manage your NovaGear orders.',
                style: TextStyle(color: NovaGearColors.textMuted, fontSize: 13),
              ),
            )
          else
            ordersAsync.when(
              loading: () => const Center(
                child: Padding(
                  padding: EdgeInsets.all(24),
                  child: CircularProgressIndicator(color: NovaGearColors.indigo),
                ),
              ),
              error: (err, _) => Text(
                extractApiError(err, 'Failed to load orders'),
                style: const TextStyle(color: NovaGearColors.rose),
              ),
              data: (orders) {
                if (orders.isEmpty) {
                  return Container(
                    padding: const EdgeInsets.all(20),
                    decoration: BoxDecoration(
                      color: NovaGearColors.bgCard,
                      borderRadius: BorderRadius.circular(18),
                      border: Border.all(color: NovaGearColors.borderCard),
                    ),
                    child: const Text(
                      'No orders yet. Place your first order from Cart!',
                      style: TextStyle(color: NovaGearColors.textMuted, fontSize: 13),
                    ),
                  );
                }
                return Column(
                  children: orders
                      .map(
                        (o) => _OrderCard(
                          order: o,
                          onTap: () => _showOrderDetails(context, o),
                          onCancel: o.status.toLowerCase() != 'cancelled'
                              ? () => _cancelOrder(o.id)
                              : null,
                        ),
                      )
                      .toList(),
                );
              },
            ),
        ],
      ),
    );
  }
  void _showOrderDetails(BuildContext context, OrderSummary order) {
    final isCancelled = order.status.toLowerCase() == 'cancelled';
    final statusColor = isCancelled ? NovaGearColors.rose : NovaGearColors.emerald;
    final local = order.createdAtUtc.toLocal();
    final dateStr =
        '${local.year}-${local.month.toString().padLeft(2, '0')}-${local.day.toString().padLeft(2, '0')} '
        '${local.hour.toString().padLeft(2, '0')}:${local.minute.toString().padLeft(2, '0')}';

    showModalBottomSheet<void>(
      context: context,
      backgroundColor: NovaGearColors.bgCard,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(24)),
      ),
      builder: (ctx) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(20, 16, 20, 24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Center(
                child: Container(
                  width: 40,
                  height: 4,
                  decoration: BoxDecoration(
                    color: NovaGearColors.borderCard,
                    borderRadius: BorderRadius.circular(999),
                  ),
                ),
              ),
              const SizedBox(height: 16),
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  Expanded(
                    child: Text(
                      order.orderNumber,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: const TextStyle(
                        color: NovaGearColors.textPrimary,
                        fontSize: 17,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                  ),
                  const SizedBox(width: 10),
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                    decoration: BoxDecoration(
                      color: statusColor.withValues(alpha: 0.15),
                      borderRadius: BorderRadius.circular(999),
                      border: Border.all(color: statusColor.withValues(alpha: 0.4)),
                    ),
                    child: Text(
                      order.status,
                      style: TextStyle(
                        color: statusColor,
                        fontSize: 11,
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 4),
              Text(
                'Placed on $dateStr',
                style: const TextStyle(color: NovaGearColors.textMuted, fontSize: 12),
              ),
              const SizedBox(height: 14),
              const Divider(color: NovaGearColors.borderCard, height: 1),
              const SizedBox(height: 12),
              ...order.items.map(
                (item) => Padding(
                  padding: const EdgeInsets.only(bottom: 10),
                  child: Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      Expanded(
                        child: Text(
                          '${item.productName} × ${item.quantity}',
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(
                            color: NovaGearColors.textPrimary,
                            fontSize: 13,
                          ),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Text(
                        '\$${(item.unitPrice * item.quantity).toStringAsFixed(2)}',
                        style: const TextStyle(
                          color: NovaGearColors.textMuted,
                          fontSize: 13,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ],
                  ),
                ),
              ),
              const Divider(color: NovaGearColors.borderCard, height: 1),
              const SizedBox(height: 12),
              Row(
                mainAxisAlignment: MainAxisAlignment.spaceBetween,
                children: [
                  const Text(
                    'Total',
                    style: TextStyle(
                      color: NovaGearColors.textMuted,
                      fontSize: 14,
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                  Text(
                    '\$${order.totalAmount.toStringAsFixed(2)}',
                    style: const TextStyle(
                      color: NovaGearColors.textPrimary,
                      fontSize: 18,
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                ],
              ),
              if (!isCancelled) ...[
                const SizedBox(height: 16),
                OutlinedButton(
                  onPressed: () {
                    Navigator.of(ctx).pop();
                    _cancelOrder(order.id);
                  },
                  style: OutlinedButton.styleFrom(
                    side: BorderSide(color: NovaGearColors.rose.withValues(alpha: 0.5)),
                    foregroundColor: NovaGearColors.rose,
                    padding: const EdgeInsets.symmetric(vertical: 12),
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                  ),
                  child: const Text('Cancel Order'),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

class _ProfileCard extends StatelessWidget {
  final AuthUser user;
  final VoidCallback onLogout;

  const _ProfileCard({required this.user, required this.onLogout});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: NovaGearColors.bgCardGlass,
        borderRadius: BorderRadius.circular(20),
        border: Border.all(color: NovaGearColors.indigo.withValues(alpha: 0.45)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Expanded(
                child: Text(
                  user.fullName,
                  style: const TextStyle(
                    color: NovaGearColors.textPrimary,
                    fontSize: 16,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                decoration: BoxDecoration(
                  color: NovaGearColors.indigo,
                  borderRadius: BorderRadius.circular(999),
                ),
                child: Text(
                  user.role,
                  style: const TextStyle(
                    color: Colors.white,
                    fontSize: 11,
                    fontWeight: FontWeight.w600,
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 6),
          Text(
            '${user.email} · Stored in flutter_secure_storage',
            style: const TextStyle(color: NovaGearColors.textMuted, fontSize: 11),
          ),
          const SizedBox(height: 12),
          OutlinedButton.icon(
            onPressed: onLogout,
            icon: const Icon(Icons.logout, size: 16, color: NovaGearColors.rose),
            label: const Text('Sign Out', style: TextStyle(color: NovaGearColors.rose)),
            style: OutlinedButton.styleFrom(
              side: const BorderSide(color: NovaGearColors.rose),
              shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
            ),
          ),
        ],
      ),
    );
  }
}

class _AuthFormCard extends StatelessWidget {
  final bool isRegister;
  final bool loading;
  final bool googleEnabled;
  final String? errorText;
  final TextEditingController emailCtrl;
  final TextEditingController nameCtrl;
  final TextEditingController passwordCtrl;
  final VoidCallback onToggleMode;
  final VoidCallback onGoogleSignIn;
  final VoidCallback? onFillDevAdmin;
  final VoidCallback onSubmit;

  const _AuthFormCard({
    required this.isRegister,
    required this.loading,
    required this.googleEnabled,
    required this.errorText,
    required this.emailCtrl,
    required this.nameCtrl,
    required this.passwordCtrl,
    required this.onToggleMode,
    required this.onGoogleSignIn,
    required this.onFillDevAdmin,
    required this.onSubmit,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: NovaGearColors.bgCardGlass,
        borderRadius: BorderRadius.circular(20),
        border: Border.all(color: NovaGearColors.indigo.withValues(alpha: 0.45)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(
            isRegister ? 'Create Mobile Account' : 'Sign In to NovaGear',
            style: const TextStyle(
              color: NovaGearColors.textPrimary,
              fontSize: 16,
              fontWeight: FontWeight.bold,
            ),
          ),
          const SizedBox(height: 12),
          if (isRegister) ...[
            TextField(
              controller: nameCtrl,
              decoration: const InputDecoration(hintText: 'Full Name'),
            ),
            const SizedBox(height: 10),
          ],
          TextField(
            controller: emailCtrl,
            keyboardType: TextInputType.emailAddress,
            decoration: const InputDecoration(hintText: 'Email address'),
          ),
          const SizedBox(height: 10),
          TextField(
            controller: passwordCtrl,
            obscureText: true,
            decoration: const InputDecoration(hintText: 'Password'),
          ),
          if (errorText != null) ...[
            const SizedBox(height: 10),
            Text(
              errorText!,
              style: const TextStyle(color: NovaGearColors.rose, fontSize: 12),
            ),
          ],
          const SizedBox(height: 14),
          ElevatedButton(
            onPressed: loading ? null : onSubmit,
            style: ElevatedButton.styleFrom(
              backgroundColor: NovaGearColors.indigo,
              foregroundColor: Colors.white,
              padding: const EdgeInsets.symmetric(vertical: 13),
              shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
            ),
            child: loading
                ? const SizedBox(
                    height: 18,
                    width: 18,
                    child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white),
                  )
                : Text(
                    isRegister ? 'Register' : 'Sign In',
                    style: const TextStyle(fontWeight: FontWeight.bold),
                  ),
          ),
          if (googleEnabled) ...[
            const SizedBox(height: 10),
            OutlinedButton.icon(
              onPressed: loading ? null : onGoogleSignIn,
              icon: const Icon(Icons.g_mobiledata, size: 22, color: NovaGearColors.cyan),
              label: const Text(
                'Continue with Google',
                style: TextStyle(color: NovaGearColors.textPrimary, fontWeight: FontWeight.w600),
              ),
              style: OutlinedButton.styleFrom(
                padding: const EdgeInsets.symmetric(vertical: 12),
                side: const BorderSide(color: NovaGearColors.borderCard),
                backgroundColor: NovaGearColors.bgCard,
                shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
              ),
            ),
          ],
          const SizedBox(height: 8),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              TextButton(
                onPressed: onToggleMode,
                child: Text(
                  isRegister ? 'Already have an account?' : 'Create account',
                  style: const TextStyle(color: NovaGearColors.cyan, fontSize: 12),
                ),
              ),
              if (onFillDevAdmin != null)
                TextButton(
                  onPressed: onFillDevAdmin,
                  child: const Text(
                    'Fill Dev Admin',
                    style: TextStyle(color: NovaGearColors.textMuted, fontSize: 12),
                  ),
                ),
            ],
          ),
        ],
      ),
    );
  }
}

class _OrderCard extends StatelessWidget {
  final OrderSummary order;
  final VoidCallback? onTap;
  final VoidCallback? onCancel;

  const _OrderCard({required this.order, this.onTap, this.onCancel});

  @override
  Widget build(BuildContext context) {
    final isCancelled = order.status.toLowerCase() == 'cancelled';
    final statusColor = isCancelled ? NovaGearColors.rose : NovaGearColors.emerald;
    final itemsSummary = order.items
        .map((i) => '${i.productName} × ${i.quantity}')
        .join(', ');

    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(18),
      child: Container(
        margin: const EdgeInsets.only(bottom: 12),
        padding: const EdgeInsets.all(14),
        decoration: BoxDecoration(
          color: NovaGearColors.bgCard,
          borderRadius: BorderRadius.circular(18),
          border: Border.all(color: NovaGearColors.borderCard),
        ),
        child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Expanded(
                child: Text(
                  order.orderNumber,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(
                    color: NovaGearColors.textPrimary,
                    fontSize: 14,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ),
              const SizedBox(width: 10),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                decoration: BoxDecoration(
                  color: statusColor.withValues(alpha: 0.15),
                  borderRadius: BorderRadius.circular(999),
                  border: Border.all(color: statusColor.withValues(alpha: 0.4)),
                ),
                child: Text(
                  order.status,
                  style: TextStyle(
                    color: statusColor,
                    fontSize: 11,
                    fontWeight: FontWeight.w600,
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 6),
          Text(
            itemsSummary,
            style: const TextStyle(color: NovaGearColors.textMuted, fontSize: 12),
          ),
          const SizedBox(height: 10),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Expanded(
                child: Text(
                  '\$${order.totalAmount.toStringAsFixed(2)}',
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(
                    color: NovaGearColors.textPrimary,
                    fontSize: 16,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ),
              if (onCancel != null) ...[
                const SizedBox(width: 10),
                GestureDetector(
                  onTap: onCancel,
                  child: Container(
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                    decoration: BoxDecoration(
                      color: NovaGearColors.rose.withValues(alpha: 0.16),
                      borderRadius: BorderRadius.circular(10),
                      border: Border.all(color: NovaGearColors.rose.withValues(alpha: 0.4)),
                    ),
                    child: const Text(
                      'Cancel Order',
                      style: TextStyle(
                        color: NovaGearColors.rose,
                        fontSize: 11,
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                  ),
                ),
              ],
            ],
          ),
        ],
      ),
      ),
    );
  }
}
