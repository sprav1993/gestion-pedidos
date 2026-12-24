import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Order } from '../models/order';
import { OrderStatusBadge } from './order-status-badge';

@Component({
  selector: 'app-order-table',
  imports: [CurrencyPipe, DatePipe, OrderStatusBadge, RouterLink],
  templateUrl: './order-table.html',
  styleUrl: './order-table.css',
})
export class OrderTable {
  readonly orders = input.required<Order[]>();
  /** Cambia el mensaje cuando no hay resultados. */
  readonly filtered = input(false);
  readonly highlightedId = input<number | null>(null);
}
