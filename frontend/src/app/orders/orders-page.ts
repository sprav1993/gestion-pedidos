import { httpResource } from '@angular/common/http';
import { Component, effect, inject, signal } from '@angular/core';
import { AppHeader } from '../core/app-header';
import { SessionStore } from '../core/session-store';
import { DemoGuide } from './demo-guide';
import { NewOrderForm } from './new-order-form';
import { OrderPage, RegistrationResult } from './order';
import { OrderTable } from './order-table';

const PAGE_SIZE = 8;
const PENDING_REFRESH_MS = 10_000;

@Component({
  selector: 'app-orders-page',
  imports: [AppHeader, DemoGuide, NewOrderForm, OrderTable],
  templateUrl: './orders-page.html',
  styleUrl: './orders-page.css',
})
export class OrdersPage {
  private readonly session = inject(SessionStore).session;
  protected readonly page = signal(1);
  protected readonly lastResult = signal<RegistrationResult | null>(null);
  protected readonly retryRecognized = signal(false);
  protected readonly placeholderRows = Array.from({ length: PAGE_SIZE });

  /** Se vuelve a pedir sola cuando cambia la página o el cliente. */
  protected readonly orders = httpResource<OrderPage>(() => {
    const customerId = this.session()?.customerId;
    if (customerId == null) return undefined;
    return {
      url: `/api/customers/${customerId}/orders`,
      params: { page: this.page(), pageSize: PAGE_SIZE },
    };
  });

  constructor() {
    // Mientras haya pendientes, vuelve a consultar para mostrar cuándo pasan a procesados.
    effect((onCleanup) => {
      if (!this.orders.hasValue()) return;
      if (this.orders.value().items.every((order) => order.status === 'Processed')) return;
      const timer = setTimeout(() => this.orders.reload(), PENDING_REFRESH_MS);
      onCleanup(() => clearTimeout(timer));
    });
  }

  protected showRegistered(result: RegistrationResult): void {
    this.lastResult.set(result);
    if (result.replayed) this.retryRecognized.set(true);
    if (this.page() === 1) this.orders.reload();
    else this.page.set(1);
  }
}
