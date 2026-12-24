import { CurrencyPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, output, signal } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { finalize } from 'rxjs';
import { NewOrder, RegistrationResult } from './order';
import { OrdersApi } from './orders-api';

interface Submission {
  idempotencyKey: string;
  order: NewOrder;
}

@Component({
  selector: 'app-new-order-form',
  imports: [ReactiveFormsModule, CurrencyPipe],
  templateUrl: './new-order-form.html',
  styleUrl: './new-order-form.css',
})
export class NewOrderForm {
  private readonly ordersApi = inject(OrdersApi);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly registered = output<RegistrationResult>();

  protected readonly form = this.fb.group({
    reference: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(50)]],
    total: this.fb.control<number | null>(null, [
      Validators.required,
      Validators.min(0.01),
      Validators.max(1_000_000),
      maxTwoDecimals,
    ]),
  });

  protected readonly sending = signal(false);
  protected readonly result = signal<RegistrationResult | null>(null);
  protected readonly error = signal<string | null>(null);

  /** Envío sin respuesta definitiva. Conserva su clave para reintentar sin duplicar. */
  private pending: Submission | null = null;
  private lastSubmission: Submission | null = null;

  protected register(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;

    const { reference, total } = this.form.getRawValue();
    const order = { reference: reference.trim(), total: total! };

    const isRetry =
      this.pending?.order.reference === order.reference && this.pending.order.total === order.total;

    this.submit(isRetry ? this.pending! : { idempotencyKey: crypto.randomUUID(), order });
  }

  /** Demuestra la idempotencia: repite el último envío con la misma clave. */
  protected resubmitLast(): void {
    if (this.lastSubmission) this.submit(this.lastSubmission);
  }

  private submit(submission: Submission): void {
    if (this.sending()) return;
    this.sending.set(true);
    this.error.set(null);
    this.result.set(null);
    this.pending = submission;

    this.ordersApi
      .register(submission.order, submission.idempotencyKey)
      .pipe(finalize(() => this.sending.set(false)))
      .subscribe({
        next: (result) => {
          this.pending = null;
          this.lastSubmission = submission;
          this.result.set(result);
          this.form.reset();
          this.registered.emit(result);
        },
        error: (error: unknown) => {
          const rejection = toRejectionMessage(error);
          // Con un rechazo (4xx) el servidor ya decidió. Sin respuesta, no se sabe: se guarda la clave.
          if (rejection) this.pending = null;
          this.error.set(
            rejection ??
              'No recibimos respuesta. Vuelve a pulsar Registrar: si el pedido ya se guardó, no se duplicará.',
          );
        },
      });
  }
}

function maxTwoDecimals(control: AbstractControl<number | null>): ValidationErrors | null {
  return control.value === null || /^\d+(\.\d{1,2})?$/.test(String(control.value))
    ? null
    : { decimals: true };
}

function toRejectionMessage(error: unknown): string | null {
  if (!(error instanceof HttpErrorResponse) || error.status < 400 || error.status >= 500)
    return null;
  switch (error.status) {
    case 401:
      return 'Tu sesión venció. Vuelve a entrar.';
    case 409:
      return 'Ya tienes un pedido con esa referencia. Usa otra.';
    default:
      return 'La API no aceptó el pedido. Revisa la referencia y el total.';
  }
}
