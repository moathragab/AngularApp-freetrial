import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { CategoryListItem, PagedResult, ProductListItem } from './api.models';

@Injectable({ providedIn: 'root' })
export class CatalogService {
  private readonly http = inject(HttpClient);

  getCategories() {
    return this.http.get<CategoryListItem[]>('/api/catalog/categories');
  }

  getProducts(options?: { categoryId?: string; search?: string; page?: number; pageSize?: number }) {
    let params = new HttpParams();
    if (options?.categoryId) params = params.set('categoryId', options.categoryId);
    if (options?.search) params = params.set('search', options.search);
    if (options?.page) params = params.set('page', options.page);
    if (options?.pageSize) params = params.set('pageSize', options.pageSize);

    return this.http.get<PagedResult<ProductListItem>>('/api/catalog/products', { params });
  }

  createCategory(name: string, slug: string) {
    return this.http.post('/api/catalog/categories', { name, slug });
  }

  createProduct(payload: {
    categoryId: string;
    name: string;
    sku: string;
    price: number;
    stockQuantity: number;
  }) {
    return this.http.post('/api/catalog/products', payload);
  }
}
