import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable, timeout } from 'rxjs';
import { NewOrder, RegistrationResult } from './order';

const REQUEST_TIMEOUT_MS = 15_000;

@Injectable({ providedIn: 'root' })
export class OrdersApi {
  private readonly http = inject(HttpClient);

  register(order: NewOrder, idempotencyKey: string): Observable<RegistrationResult> {
    return this.http
      .post<RegistrationResult['order']>('/api/orders', order, {
        headers: { 'Idempotency-Key': idempotencyKey },
        observe: 'response',
      })
      .pipe(
        timeout(REQUEST_TIMEOUT_MS),
        map((response) => ({
          order: response.body!,
          replayed: response.headers.has('Idempotency-Replayed'),
        })),
      );
  }
}
