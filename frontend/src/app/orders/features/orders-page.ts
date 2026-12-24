import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { SessionStore } from '../../core/data-access/session-store';
import { AppHeader } from '../../shared/ui/app-header';
import { OrdersApi } from '../data-access/orders-api';
import { OrderFilter, OrderStatus, RegistrationResult } from '../models/order';
import { DemoGuide } from '../ui/demo-guide';
import { OrderFilters } from '../ui/order-filters';
import { OrderTable } from '../ui/order-table';
import { NewOrderForm } from './new-order-form';

const PAGE_SIZE = 8;
const PENDING_REFRESH_MS = 30_000;

/** La página y los filtros viven en la URL: al volver del detalle, la lista sigue igual. */
@Component({
  selector: 'app-orders-page',
  imports: [AppHeader, DemoGuide, NewOrderForm, OrderFilters, OrderTable],
  templateUrl: './orders-page.html',
  styleUrl: './orders-page.css',
})
export class OrdersPage {
  private readonly session = inject(SessionStore).session;
  private readonly router = inject(Router);

  readonly page = input(1, { transform: (value: unknown) => Number(value) || 1 });
  readonly status = input<OrderStatus | '', OrderStatus | undefined>('', {
    transform: (value) => value ?? '',
  });
  readonly reference = input<string, string | undefined>('', {
    transform: (value) => value ?? '',
  });

  protected readonly filter = computed<OrderFilter>(() => ({
    status: this.status(),
    reference: this.reference(),
  }));
  protected readonly filtered = computed(() => !!this.status() || !!this.reference());
  protected readonly lastResult = signal<RegistrationResult | null>(null);
  protected readonly retryRecognized = signal(false);
  protected readonly placeholderRows = Array.from({ length: PAGE_SIZE });

  /** Se vuelve a pedir sola cuando cambia la página, el filtro o el cliente. */
  protected readonly orders = inject(OrdersApi).list(() => {
    const customerId = this.session()?.customerId;
    return customerId == null
      ? undefined
      : { customerId, ...this.filter(), page: this.page(), pageSize: PAGE_SIZE };
  });

  constructor() {
    // Mientras haya pendientes, vuelve a consultar para mostrar cuándo pasan a procesados.
    effect((onCleanup) => {
      if (!this.orders.hasValue()) return;
      if (!this.orders.value().items.some((order) => order.status === 'Pending')) return;
      const timer = setTimeout(() => this.orders.reload(), PENDING_REFRESH_MS);
      onCleanup(() => clearTimeout(timer));
    });
  }

  protected goToPage(page: number): void {
    this.navigate({ ...this.filter(), page });
  }

  protected applyFilter(filter: OrderFilter): void {
    this.navigate({ ...filter, page: 1 });
  }

  protected showRegistered(result: RegistrationResult): void {
    this.lastResult.set(result);
    if (result.replayed) this.retryRecognized.set(true);
    if (this.page() === 1 && !this.filtered()) this.orders.reload();
    else this.navigate({ status: '', reference: '', page: 1 });
  }

  private navigate({ status, reference, page }: OrderFilter & { page: number }): void {
    void this.router.navigate(['/orders'], {
      queryParams: {
        status: status || null,
        reference: reference || null,
        page: page > 1 ? page : null,
      },
    });
  }
}
