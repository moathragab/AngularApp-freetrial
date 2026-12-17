import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormsModule } from '@angular/forms';
import { App } from './app';
import { ProductListItem } from './core/api.models';

describe('App', () => {
  let component: App;
  let fixture: ComponentFixture<App>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [App],
      imports: [FormsModule],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(App);
    component = fixture.componentInstance;
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should create the app', () => {
    expect(component).toBeTruthy();
  });

  it('should load catalog, health, current user, and google config on init', () => {
    component.ngOnInit();

    const catReq = httpMock.expectOne('/api/catalog/categories');
    expect(catReq.request.method).toBe('GET');
    catReq.flush([{ id: '1', name: 'Audio', slug: 'audio', activeProductCount: 1 }]);

    const prodReq = httpMock.expectOne('/api/catalog/products?page=1&pageSize=20');
    expect(prodReq.request.method).toBe('GET');
    prodReq.flush({
      items: [
        {
          id: 'p1',
          categoryId: '1',
          categoryName: 'Audio',
          name: 'NovaPods Pro ANC',
          sku: 'NV-ANC-01',
          price: 249,
          stockQuantity: 14,
          isActive: true,
        },
      ],
      page: 1,
      pageSize: 20,
      totalCount: 1,
      totalPages: 1,
      hasPreviousPage: false,
      hasNextPage: false,
    });

    const healthReq = httpMock.expectOne('/api/health');
    expect(healthReq.request.method).toBe('GET');
    healthReq.flush({
      status: 'Healthy',
      database: 'Healthy',
      redis: 'Healthy',
      timestampUtc: '2026-12-17T00:00:00Z',
    });

    const meReq = httpMock.expectOne('/api/auth/me');
    expect(meReq.request.method).toBe('GET');
    meReq.flush('Unauthorized', { status: 401, statusText: 'Unauthorized' });

    const googleReq = httpMock.expectOne('/api/auth/google-config');
    expect(googleReq.request.method).toBe('GET');
    googleReq.flush({ enabled: false, clientId: null });

    expect(component.categories().length).toBe(1);
    expect(component.products().length).toBe(1);
    expect(component.health()?.status).toBe('Healthy');
  });

  it('should map NovaGear SKUs to product images and manage cart items', () => {
    const sample: ProductListItem = {
      id: 'p1',
      categoryId: '1',
      categoryName: 'Audio',
      name: 'NovaPods Pro ANC',
      sku: 'NV-ANC-01',
      price: 249,
      stockQuantity: 5,
      isActive: true,
    };

    expect(component.getProductImage(sample)).toBe('images/novapods-pro.jpg');

    component.addToCart(sample);
    component.addToCart(sample);
    expect(component.cartCount()).toBe(2);
    expect(component.cartTotal()).toBe(498);

    component.updateCartQty('p1', -1);
    expect(component.cartCount()).toBe(1);

    component.removeFromCart('p1');
    expect(component.cartCount()).toBe(0);
  });
});
