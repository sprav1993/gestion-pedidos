import { CurrencyPipe } from '@angular/common';
import { Component, inject, output, signal } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { finalize, Observable } from 'rxjs';
import { isRejection, OrderRegistration } from '../data-access/order-registration';
import { RegistrationResult } from '../models/order';
import { createOrderForm, OrderFields, readOrder } from '../ui/order-fields';

@Component({
  selector: 'app-new-order-form',
  imports: [ReactiveFormsModule, CurrencyPipe, OrderFields],
  providers: [OrderRegistration],
  templateUrl: './new-order-form.html',
  styleUrl: './new-order-form.css',
})
export class NewOrderForm {
  private readonly registration = inject(OrderRegistration);

  readonly registered = output<RegistrationResult>();

  protected readonly form = createOrderForm();
  protected readonly sending = signal(false);
  protected readonly result = signal<RegistrationResult | null>(null);
  protected readonly error = signal<string | null>(null);

  protected register(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.sending()) return;

    this.send(this.registration.register(readOrder(this.form)));
  }

  protected resubmitLast(): void {
    if (this.sending()) return;
    const resubmission = this.registration.resubmitLast();
    if (resubmission) this.send(resubmission);
  }

  private send(submission: Observable<RegistrationResult>): void {
    this.sending.set(true);
    this.error.set(null);
    this.result.set(null);

    submission.pipe(finalize(() => this.sending.set(false))).subscribe({
      next: (result) => {
        this.result.set(result);
        this.form.reset();
        this.registered.emit(result);
      },
      error: (error: unknown) => this.error.set(toErrorMessage(error)),
    });
  }
}

function toErrorMessage(error: unknown): string {
  if (!isRejection(error))
    return 'No recibimos respuesta. Vuelve a pulsar Registrar: si el pedido ya se guardó, no se duplicará.';
  switch (error.status) {
    case 401:
      return 'Tu sesión venció. Vuelve a entrar.';
    case 409:
      return 'Ya tienes un pedido con esa referencia. Usa otra.';
    default:
      return 'La API no aceptó el pedido. Revisa la referencia y el total.';
  }
}
