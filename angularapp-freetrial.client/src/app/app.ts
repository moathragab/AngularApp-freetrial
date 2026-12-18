import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import {
  Component,
  ElementRef,
  OnInit,
  computed,
  effect,
  inject,
  isDevMode,
  signal,
  viewChild,
} from '@angular/core';
import { retry, timer } from 'rxjs';
import {
  CategoryListItem,
  OrderSummary,
  ProductListItem,
  extractApiError,
} from './core/api.models';
import { AuthService } from './core/auth.service';
import { CatalogService } from './core/catalog.service';
import { OrdersService } from './core/orders.service';

interface HealthStatus {
  status: string;
  database: string;
  redis: string;
  dbError?: string | null;
  redisError?: string | null;
  timestampUtc: string;
}

export interface CartItem {
  product: ProductListItem;
  quantity: number;
}

@Component({
  selector: 'app-root',
  standalone: false,
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App implements OnInit {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);
  private readonly catalogService = inject(CatalogService);
  private readonly ordersService = inject(OrdersService);

  // Navigation & Drawer
  readonly showDevHelpers = isDevMode();
  readonly activeView = signal<'storefront' | 'console'>(
    typeof window !== 'undefined' && window.location.pathname === '/console'
      ? 'console'
      : 'storefront'
  );
  readonly cartOpen = signal(false);
  readonly cart = signal<CartItem[]>([]);
  readonly cartCount = computed(() => this.cart().reduce((sum, item) => sum + item.quantity, 0));
  readonly cartTotal = computed(() =>
    this.cart().reduce((sum, item) => sum + item.product.price * item.quantity, 0)
  );

  // Infrastructure health
  readonly health = signal<HealthStatus | null>(null);
  readonly healthLoading = signal(false);
  readonly healthError = signal<string | null>(null);

  // Auth form
  authMode: 'login' | 'register' = 'login';
  email = '';
  fullName = '';
  password = '';
  readonly googleEnabled = signal(false);
  private readonly googleClientId = signal<string | null>(null);
  private readonly googleScriptLoaded = signal(false);
  private googleInitialized = false;
  readonly googleBtnRef = viewChild<ElementRef<HTMLDivElement>>('googleBtn');

  constructor() {
    effect(() => {
      const btnEl = this.googleBtnRef()?.nativeElement;
      const clientId = this.googleClientId();
      const ready = this.googleScriptLoaded();
      if (btnEl && clientId && ready && btnEl.childElementCount === 0) {
        this.renderGoogleButton(btnEl, clientId);
      }
    });
  }

  // Catalog state
  readonly categories = signal<CategoryListItem[]>([]);
  readonly products = signal<ProductListItem[]>([]);
  readonly selectedCategoryId = signal<string>('');
  searchTerm = '';

  readonly totalCatalogProducts = computed(() =>
    this.categories().reduce((sum, c) => sum + c.activeProductCount, 0)
  );

  readonly featuredProduct = computed(() => {
    const list = this.products();
    return (
      list.find((p) => p.sku === 'NV-ANC-01') ??
      list.find((p) => p.stockQuantity > 0) ??
      list[0] ??
      null
    );
  });

  readonly gridProducts = computed(() => {
    const list = this.products();
    const featured = this.featuredProduct();
    if (!featured || this.selectedCategoryId() || this.searchTerm.trim()) {
      return list;
    }
    const remaining = list.filter((p) => p.id !== featured.id);
    return remaining.length > 0 ? remaining : list;
  });

  // Admin creation form
  newCategoryName = '';
  newCategorySlug = '';
  newProductCategoryId = '';
  newProductName = '';
  newProductSku = '';
  newProductPrice = 100;
  newProductStock = 10;

  // Orders state
  readonly orders = signal<OrderSummary[]>([]);

  // Feedback banner
  readonly statusMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit() {
    this.loadCatalog();
    this.checkHealth();
    this.auth.loadCurrentUser().subscribe((u) => {
      if (u) this.loadOrders();
    });
    this.initGoogleSignIn();
  }

  setView(view: 'storefront' | 'console') {
    this.activeView.set(view);
    if (typeof window !== 'undefined' && window.history?.replaceState) {
      const targetPath = view === 'console' ? '/console' : '/';
      if (window.location.pathname !== targetPath) {
        window.history.replaceState(null, '', targetPath);
      }
    }
    if (view === 'console' && this.auth.isLoggedIn()) {
      this.loadOrders();
    }
  }

  scrollToCatalog() {
    this.activeView.set('storefront');
    setTimeout(() => {
      document.getElementById('featured-gear')?.scrollIntoView({ behavior: 'smooth' });
    }, 50);
  }

  getProductImage(product: ProductListItem): string {
    const sku = product.sku.toUpperCase();
    const name = product.name.toLowerCase();
    const category = product.categoryName.toLowerCase();

    if (sku === 'NV-ANC-01' || name.includes('novapods') || category.includes('audio')) {
      return 'images/novapods-pro.jpg';
    }
    if (sku === 'NV-KB-002' || name.includes('keychron') || category.includes('keyboard')) {
      return 'images/keychron-q1.jpg';
    }
    if (sku === 'NV-DP-004' || name.includes('studio display') || category.includes('display')) {
      return 'images/studio-display.jpg';
    }
    if (sku === 'NV-MS-009' || name.includes('aeroglide') || category.includes('accessor')) {
      return 'images/aeroglide-mouse.jpg';
    }
    return 'images/novapods-pro.jpg';
  }

  private initGoogleSignIn() {
    this.auth
      .getGoogleConfig()
      .pipe(retry({ count: 3, delay: (err) => this.retryIfBackendStarting(err) }))
      .subscribe({
        next: (cfg) => {
          this.googleEnabled.set(cfg.enabled);
          if (cfg.enabled && cfg.clientId) {
            this.googleClientId.set(cfg.clientId);
            this.loadGoogleScript();
          }
        },
        error: () => this.googleEnabled.set(false),
      });
  }

  private loadGoogleScript() {
    const win = window as unknown as { google?: { accounts?: { id?: unknown } } };
    if (win.google?.accounts?.id) {
      this.googleScriptLoaded.set(true);
      return;
    }

    if (document.querySelector('script[src="https://accounts.google.com/gsi/client"]')) {
      return;
    }

    const script = document.createElement('script');
    script.src = 'https://accounts.google.com/gsi/client';
    script.async = true;
    script.defer = true;
    script.onload = () => this.googleScriptLoaded.set(true);
    document.head.appendChild(script);
  }

  private renderGoogleButton(container: HTMLElement, clientId: string) {
    const win = window as unknown as {
      google?: {
        accounts: {
          id: {
            initialize: (cfg: { client_id: string; callback: (r: { credential: string }) => void }) => void;
            renderButton: (el: HTMLElement, opts: { theme: string; size: string }) => void;
          };
        };
      };
    };

    if (!win.google) return;

    if (!this.googleInitialized) {
      win.google.accounts.id.initialize({
        client_id: clientId,
        callback: (response) => {
          this.clearMessages();
          this.auth.loginWithGoogle(response.credential).subscribe({
            next: (user) => {
              this.statusMessage.set(`Signed in with Google as ${user.email}`);
              this.loadOrders();
            },
            error: (err) => this.errorMessage.set(extractApiError(err, 'Google Sign-In failed')),
          });
        },
      });
      this.googleInitialized = true;
    }

    win.google.accounts.id.renderButton(container, {
      theme: 'outline',
      size: 'large',
    });
  }

  checkHealth() {
    this.healthLoading.set(true);
    this.healthError.set(null);
    this.http
      .get<HealthStatus>('/api/health')
      .pipe(retry({ count: 3, delay: (err) => this.retryIfBackendStarting(err) }))
      .subscribe({
        next: (result) => {
          this.health.set(result);
          this.healthLoading.set(false);
        },
        error: (err) => {
          this.health.set(err.error && err.error.status ? err.error : null);
          this.healthError.set(extractApiError(err, 'Health check failed'));
          this.healthLoading.set(false);
        },
      });
  }

  fillDevAdmin() {
    if (!this.showDevHelpers) return;
    this.authMode = 'login';
    this.email = 'admin@local.dev';
    this.password = 'Admin123!';
  }

  submitAuth() {
    this.clearMessages();
    const request$ =
      this.authMode === 'login'
        ? this.auth.login(this.email, this.password)
        : this.auth.register(this.email, this.fullName, this.password);

    request$.subscribe({
      next: (user) => {
        this.statusMessage.set(`Signed in as ${user.email} (${user.role})`);
        this.password = '';
        this.loadOrders();
      },
      error: (err) => this.errorMessage.set(extractApiError(err, 'Authentication failed')),
    });
  }

  logout() {
    this.clearMessages();
    this.auth.logout().subscribe({
      next: () => {
        this.orders.set([]);
        this.statusMessage.set('Signed out.');
        this.activeView.set('storefront');
      },
      error: (err) => this.errorMessage.set(extractApiError(err, 'Logout failed')),
    });
  }

  loadCatalog() {
    this.catalogService
      .getCategories()
      .pipe(retry({ count: 3, delay: (err) => this.retryIfBackendStarting(err) }))
      .subscribe({
        next: (cats) => {
          this.errorMessage.set(null);
          this.categories.set(cats);
          if (!this.newProductCategoryId && cats.length > 0) {
            this.newProductCategoryId = cats[0].id;
          }
        },
        error: (err) => this.errorMessage.set(extractApiError(err, 'Failed to load categories')),
      });

    this.catalogService
      .getProducts({
        categoryId: this.selectedCategoryId() || undefined,
        search: this.searchTerm || undefined,
        page: 1,
        pageSize: 20,
      })
      .pipe(retry({ count: 3, delay: (err) => this.retryIfBackendStarting(err) }))
      .subscribe({
        next: (paged) => {
          this.errorMessage.set(null);
          this.products.set(paged.items);
        },
        error: (err) => this.errorMessage.set(extractApiError(err, 'Failed to load products')),
      });
  }

  private retryIfBackendStarting(err: unknown) {
    if (err instanceof HttpErrorResponse && (err.status === 0 || err.status === 502 || err.status === 504)) {
      return timer(1500);
    }
    throw err;
  }

  filterByCategory(categoryId: string) {
    this.selectedCategoryId.set(categoryId);
    this.loadCatalog();
  }

  createCategory() {
    this.clearMessages();
    this.catalogService.createCategory(this.newCategoryName, this.newCategorySlug).subscribe({
      next: () => {
        this.statusMessage.set(`Category '${this.newCategoryName}' created.`);
        this.newCategoryName = '';
        this.newCategorySlug = '';
        this.loadCatalog();
      },
      error: (err) => this.errorMessage.set(extractApiError(err)),
    });
  }

  createProduct() {
    this.clearMessages();
    this.catalogService
      .createProduct({
        categoryId: this.newProductCategoryId,
        name: this.newProductName,
        sku: this.newProductSku,
        price: Number(this.newProductPrice),
        stockQuantity: Number(this.newProductStock),
      })
      .subscribe({
        next: () => {
          this.statusMessage.set(`Product '${this.newProductName}' created.`);
          this.newProductName = '';
          this.newProductSku = '';
          this.loadCatalog();
        },
        error: (err) => this.errorMessage.set(extractApiError(err)),
      });
  }

  addToCart(product: ProductListItem) {
    if (product.stockQuantity <= 0) return;
    this.cart.update((items) => {
      const existing = items.find((i) => i.product.id === product.id);
      if (existing) {
        const nextQty = Math.min(existing.quantity + 1, product.stockQuantity);
        return items.map((i) => (i.product.id === product.id ? { ...i, quantity: nextQty } : i));
      }
      return [...items, { product, quantity: 1 }];
    });
    this.statusMessage.set(`Added ${product.name} to cart.`);
  }

  updateCartQty(productId: string, delta: number) {
    this.cart.update((items) =>
      items
        .map((i) =>
          i.product.id === productId
            ? { ...i, quantity: Math.min(i.quantity + delta, i.product.stockQuantity) }
            : i
        )
        .filter((i) => i.quantity > 0)
    );
  }

  removeFromCart(productId: string) {
    this.cart.update((items) => items.filter((i) => i.product.id !== productId));
  }

  checkoutCart() {
    this.clearMessages();
    if (!this.auth.isLoggedIn()) {
      this.cartOpen.set(false);
      this.activeView.set('console');
      this.errorMessage.set('Please sign in first to complete your order.');
      return;
    }

    const items = this.cart().map((i) => ({ productId: i.product.id, quantity: i.quantity }));
    if (items.length === 0) return;

    this.ordersService.placeCartOrder(items).subscribe({
      next: () => {
        this.cart.set([]);
        this.cartOpen.set(false);
        this.statusMessage.set('Order confirmed! Outbox job queued in Hangfire.');
        this.loadCatalog();
        this.loadOrders();
      },
      error: (err) => this.errorMessage.set(extractApiError(err)),
    });
  }

  placeOrder(product: ProductListItem) {
    this.clearMessages();
    if (!this.auth.isLoggedIn()) {
      this.activeView.set('console');
      this.errorMessage.set('Please sign in first to place an order.');
      return;
    }
    this.ordersService.placeOrder(product.id, 1).subscribe({
      next: () => {
        this.statusMessage.set(`Ordered 1x ${product.name}.`);
        this.loadCatalog();
        this.loadOrders();
      },
      error: (err) => this.errorMessage.set(extractApiError(err)),
    });
  }

  loadOrders() {
    this.ordersService.getMyOrders().subscribe({
      next: (list) => this.orders.set(list),
      error: () => this.orders.set([]),
    });
  }

  cancelOrder(orderId: string) {
    this.clearMessages();
    this.ordersService.cancelOrder(orderId).subscribe({
      next: () => {
        this.statusMessage.set('Order cancelled and stock restored.');
        this.loadCatalog();
        this.loadOrders();
      },
      error: (err) => this.errorMessage.set(extractApiError(err)),
    });
  }

  private clearMessages() {
    this.statusMessage.set(null);
    this.errorMessage.set(null);
  }
}
