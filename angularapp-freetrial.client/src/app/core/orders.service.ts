import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { OrderSummary } from './api.models';

@Injectable({ providedIn: 'root' })
export class OrdersService {
  private readonly http = inject(HttpClient);

  getMyOrders() {
    return this.http.get<OrderSummary[]>('/api/orders');
  }

  placeOrder(productId: string, quantity: number) {
    return this.http.post('/api/orders', {
      items: [{ productId, quantity }]
    });
  }

  placeCartOrder(items: { productId: string; quantity: number }[]) {
    return this.http.post('/api/orders', { items });
  }

  cancelOrder(orderId: string) {
    return this.http.post(`/api/orders/${orderId}/cancel`, null);
  }
}
