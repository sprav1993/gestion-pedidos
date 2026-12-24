import { Component, input } from '@angular/core';
import { OrderStatus } from '../models/order';

@Component({
  selector: 'app-order-status-badge',
  template: `
    @switch (status()) {
      @case ('Pending') {
        <span class="badge badge-pending">Pendiente</span>
      }
      @case ('Processed') {
        <span class="badge badge-processed">Procesado</span>
      }
      @case ('Cancelled') {
        <span class="badge badge-cancelled">Anulado</span>
      }
    }
  `,
  styleUrl: './order-status-badge.css',
})
export class OrderStatusBadge {
  readonly status = input.required<OrderStatus>();
}
