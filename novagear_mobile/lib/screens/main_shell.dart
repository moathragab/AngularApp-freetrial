import 'package:material_ui/material_ui.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../providers/app_providers.dart';
import '../theme/novagear_theme.dart';
import 'cart_screen.dart';
import 'home_screen.dart';
import 'orders_auth_screen.dart';

class MainShell extends ConsumerStatefulWidget {
  const MainShell({super.key});

  @override
  ConsumerState<MainShell> createState() => _MainShellState();
}

class _MainShellState extends ConsumerState<MainShell> {
  int _tabIndex = 0;

  @override
  Widget build(BuildContext context) {
    final cartLines = ref.watch(cartProvider);
    final cartCount = cartLines.fold<int>(0, (sum, l) => sum + l.quantity);

    final pages = [
      const HomeScreen(),
      CartScreen(
        onRequireAuth: () => setState(() => _tabIndex = 2),
        onOrderPlaced: () => setState(() => _tabIndex = 2),
      ),
      const OrdersAuthScreen(),
    ];

    return Scaffold(
      backgroundColor: NovaGearColors.bgPage,
      body: Stack(
        children: [
          // Ambient Indigo & Cyan glows matching Figma design
          Positioned(
            top: -70,
            left: -60,
            child: Container(
              width: 240,
              height: 240,
              decoration: BoxDecoration(
                shape: BoxShape.circle,
                color: NovaGearColors.indigo.withValues(alpha: 0.16),
              ),
            ),
          ),
          Positioned(
            bottom: 80,
            right: -60,
            child: Container(
              width: 210,
              height: 210,
              decoration: BoxDecoration(
                shape: BoxShape.circle,
                color: NovaGearColors.cyan.withValues(alpha: 0.10),
              ),
            ),
          ),
          SafeArea(
            child: Column(
              children: [
                Expanded(child: pages[_tabIndex]),
                // Glassmorphic Bottom Nav
                Container(
                  margin: const EdgeInsets.fromLTRB(18, 4, 18, 12),
                  padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                  decoration: BoxDecoration(
                    color: NovaGearColors.bgCard.withValues(alpha: 0.94),
                    borderRadius: BorderRadius.circular(22),
                    border: Border.all(color: NovaGearColors.borderCard),
                  ),
                  child: Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      _NavTab(
                        label: 'Home',
                        icon: Icons.storefront_outlined,
                        active: _tabIndex == 0,
                        onTap: () => setState(() => _tabIndex = 0),
                      ),
                      _NavTab(
                        label: 'Cart ($cartCount)',
                        icon: Icons.shopping_bag_outlined,
                        active: _tabIndex == 1,
                        onTap: () => setState(() => _tabIndex = 1),
                      ),
                      _NavTab(
                        label: 'Orders',
                        icon: Icons.receipt_long_outlined,
                        active: _tabIndex == 2,
                        onTap: () => setState(() => _tabIndex = 2),
                      ),
                    ],
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _NavTab extends StatelessWidget {
  final String label;
  final IconData icon;
  final bool active;
  final VoidCallback onTap;

  const _NavTab({
    required this.label,
    required this.icon,
    required this.active,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
        decoration: BoxDecoration(
          color: active ? NovaGearColors.indigo.withValues(alpha: 0.25) : Colors.transparent,
          borderRadius: BorderRadius.circular(14),
        ),
        child: Row(
          children: [
            Icon(
              icon,
              size: 18,
              color: active ? NovaGearColors.textPrimary : NovaGearColors.textMuted,
            ),
            const SizedBox(width: 6),
            Text(
              label,
              style: TextStyle(
                color: active ? NovaGearColors.textPrimary : NovaGearColors.textMuted,
                fontSize: 12,
                fontWeight: active ? FontWeight.w600 : FontWeight.w500,
              ),
            ),
          ],
        ),
      ),
    );
  }
}
