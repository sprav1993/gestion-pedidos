import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, effect, inject, input, numberAttribute, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize, Observable } from 'rxjs';
import { AppHeader } from '../../shared/ui/app-header';
import { conflictCode, OrdersApi } from '../data-access/orders-api';
import { OrderDetail } from '../models/order';
import { createOrderForm, OrderFields, readOrder } from '../ui/order-fields';
import { OrderStatusBadge } from '../ui/order-status-badge';

interface Failure {
  message: string;
  /** Lo que se ve quedó desactualizado: hay que cargar el pedido otra vez. */
  outdated: boolean;
}

@Component({
  selector: 'app-order-detail-page',
  imports: [
    AppHeader,
    CurrencyPipe,
    DatePipe,
    OrderFields,
    OrderStatusBadge,
    ReactiveFormsModule,
    RouterLink,
  ],
  templateUrl: './order-detail-page.html',
  styleUrl: './order-detail-page.css',
})
export class OrderDetailPage {
  private readonly ordersApi = inject(OrdersApi);

  /** Llega desde la URL: /orders/15 */
  readonly id = input.required({ transform: numberAttribute });

  protected readonly order = this.ordersApi.get(this.id);
  protected readonly form = createOrderForm();
  protected readonly sending = signal(false);
  protected readonly confirmingCancel = signal(false);
  protected readonly success = signal<string | null>(null);
  protected readonly failure = signal<Failure | null>(null);

  constructor() {
    effect(() => {
      if (!this.order.hasValue()) return;
      const { reference, total } = this.order.value();
      this.form.reset({ reference, total });
    });
  }

  protected save(order: OrderDetail): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    this.send(
      this.ordersApi.update(order.id, readOrder(this.form), order.version),
      'Cambios guardados.',
    );
  }

  protected cancel(order: OrderDetail): void {
    this.send(this.ordersApi.cancel(order.id, order.version), 'Pedido anulado.');
  }

  protected loadCurrent(): void {
    this.failure.set(null);
    this.order.reload();
  }

  private send(change: Observable<OrderDetail>, successMessage: string): void {
    if (this.sending()) return;
    this.sending.set(true);
    this.success.set(null);
    this.failure.set(null);

    change
      .pipe(
        finalize(() => {
          this.sending.set(false);
          this.confirmingCancel.set(false);
        }),
      )
      .subscribe({
        next: (changed) => {
          this.order.set(changed);
          this.success.set(successMessage);
        },
        error: (error: unknown) => this.failure.set(toFailure(error)),
      });
  }
}

function toFailure(error: unknown): Failure {
  switch (conflictCode(error)) {
    case 'version_conflict':
      return {
        message: 'Alguien cambió este pedido después de que lo abriste. No guardamos tu cambio.',
        outdated: true,
      };
    case 'not_pending':
      return { message: 'El pedido ya no está pendiente y no se puede cambiar.', outdated: true };
    case 'duplicate_reference':
      return { message: 'Ya tienes otro pedido con esa referencia. Usa otra.', outdated: false };
    default:
      return {
        message: 'No pudimos confirmar el cambio. Carga el pedido para ver cómo quedó.',
        outdated: true,
      };
  }
}
