import { HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { NewOrder, RegistrationResult } from '../models/order';
import { OrdersApi } from './orders-api';

interface Submission {
  idempotencyKey: string;
  order: NewOrder;
}

/** Decide cuándo un envío reutiliza su clave de idempotencia y cuándo necesita una nueva. */
@Injectable()
export class OrderRegistration {
  private readonly ordersApi = inject(OrdersApi);

  /** Envío sin respuesta definitiva. Conserva su clave para reintentar sin duplicar. */
  private pending: Submission | null = null;
  private lastSubmission: Submission | null = null;

  register(order: NewOrder): Observable<RegistrationResult> {
    const isRetry =
      this.pending?.order.reference === order.reference && this.pending.order.total === order.total;

    return this.submit(isRetry ? this.pending! : { idempotencyKey: crypto.randomUUID(), order });
  }

  /** Demuestra la idempotencia: repite el último envío aceptado con la misma clave. */
  resubmitLast(): Observable<RegistrationResult> | null {
    return this.lastSubmission && this.submit(this.lastSubmission);
  }

  private submit(submission: Submission): Observable<RegistrationResult> {
    this.pending = submission;
    return this.ordersApi.register(submission.order, submission.idempotencyKey).pipe(
      tap({
        next: () => {
          this.pending = null;
          this.lastSubmission = submission;
        },
        error: (error: unknown) => {
          // Con un rechazo el servidor ya decidió. Sin respuesta, no se sabe: se guarda la clave.
          if (isRejection(error)) this.pending = null;
        },
      }),
    );
  }
}

/** El servidor respondió con un 4xx: recibió la solicitud y no la aceptó. */
export function isRejection(error: unknown): error is HttpErrorResponse {
  return error instanceof HttpErrorResponse && error.status >= 400 && error.status < 500;
}
