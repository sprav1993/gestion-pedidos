import { Component, inject, input } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { NewOrder } from '../models/order';

export type OrderForm = FormGroup<{
  reference: FormControl<string>;
  total: FormControl<number | null>;
}>;

/** Campos que comparten el registro y la edición. */
@Component({
  selector: 'app-order-fields',
  imports: [ReactiveFormsModule],
  templateUrl: './order-fields.html',
  styleUrl: './order-fields.css',
})
export class OrderFields {
  readonly form = input.required<OrderForm>();
}

/** Debe llamarse al crear el componente que contiene el formulario. */
export function createOrderForm(): OrderForm {
  const fb = inject(NonNullableFormBuilder);
  return fb.group({
    reference: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(50)]],
    total: fb.control<number | null>(null, [
      Validators.required,
      Validators.min(0.01),
      Validators.max(1_000_000),
      maxTwoDecimals,
    ]),
  });
}

/** Solo con el formulario válido. */
export function readOrder(form: OrderForm): NewOrder {
  const { reference, total } = form.getRawValue();
  return { reference: reference.trim(), total: total! };
}

function maxTwoDecimals(control: AbstractControl<number | null>): ValidationErrors | null {
  return control.value === null || /^\d+(\.\d{1,2})?$/.test(String(control.value))
    ? null
    : { decimals: true };
}
