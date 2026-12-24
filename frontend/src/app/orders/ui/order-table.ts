import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { Order } from '../models/order';

@Component({
  selector: 'app-order-table',
  imports: [CurrencyPipe, DatePipe],
  templateUrl: './order-table.html',
  styleUrl: './order-table.css',
})
export class OrderTable {
  readonly orders = input.required<Order[]>();
  readonly highlightedId = input<number | null>(null);
}
