import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { DEMO_CUSTOMERS } from '../core/demo-customers';
import { SessionStore } from '../core/session-store';
import { NewOrderForm } from './new-order-form';
import { OrderPage } from './order';
import { OrderTable } from './order-table';

const PAGE_SIZE = 8;

@Component({
  selector: 'app-orders-page',
  imports: [NewOrderForm, OrderTable],
  templateUrl: './orders-page.html',
  styleUrl: './orders-page.css',
})
export class OrdersPage {
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);

  protected readonly name = computed(() => {
    const id = this.session.customerId();
    return DEMO_CUSTOMERS.find((c) => c.id === id)?.name ?? `Cliente ${id}`;
  });

  protected readonly page = signal(1);

  /** Se vuelve a pedir sola cuando cambia la página o el cliente. */
  protected readonly orders = httpResource<OrderPage>(() => {
    const customerId = this.session.customerId();
    if (customerId === null) return undefined;
    return {
      url: `/api/customers/${customerId}/orders`,
      params: { page: this.page(), pageSize: PAGE_SIZE },
    };
  });

  protected showLatest(): void {
    if (this.page() === 1) this.orders.reload();
    else this.page.set(1);
  }

  protected signOut(): void {
    this.session.end();
    void this.router.navigate(['/login']);
  }
}
