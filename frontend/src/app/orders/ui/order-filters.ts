import { Component, effect, inject, input } from '@angular/core';
import { outputFromObservable } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { debounceTime, map } from 'rxjs';
import { OrderFilter } from '../models/order';

const TYPING_PAUSE_MS = 300;

@Component({
  selector: 'app-order-filters',
  imports: [ReactiveFormsModule],
  templateUrl: './order-filters.html',
  styleUrl: './order-filters.css',
})
export class OrderFilters {
  readonly filter = input.required<OrderFilter>();

  protected readonly form = inject(NonNullableFormBuilder).group<OrderFilter>({
    status: '',
    reference: '',
  });

  /** Espera una pausa al escribir para no consultar por cada letra. */
  readonly changed = outputFromObservable(
    this.form.valueChanges.pipe(
      debounceTime(TYPING_PAUSE_MS),
      map(() => this.form.getRawValue()),
    ),
  );

  constructor() {
    effect(() => this.form.setValue(this.filter(), { emitEvent: false }));
  }
}
