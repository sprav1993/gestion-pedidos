import { HttpClient, HttpErrorResponse, httpResource, HttpResourceRef } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable, timeout } from 'rxjs';
import { NewOrder, OrderDetail, OrderPage, OrderQuery, RegistrationResult } from '../models/order';

const REQUEST_TIMEOUT_MS = 15_000;

@Injectable({ providedIn: 'root' })
export class OrdersApi {
  private readonly http = inject(HttpClient);

  /**
   * Vuelve a consultar cuando cambian los datos que lee `query`. Sin consulta, no llama a la API.
   * Debe llamarse al crear el componente: la consulta termina con él.
   */
  list(query: () => OrderQuery | undefined): HttpResourceRef<OrderPage | undefined> {
    return httpResource<OrderPage>(() => {
      const current = query();
      if (!current) return undefined;
      const { customerId, ...params } = current;
      return { url: `/api/customers/${customerId}/orders`, params };
    });
  }

  /** También debe llamarse al crear el componente. */
  get(id: () => number): HttpResourceRef<OrderDetail | undefined> {
    return httpResource<OrderDetail>(() => `/api/orders/${id()}`);
  }

  update(id: number, order: NewOrder, version: number): Observable<OrderDetail> {
    return this.http
      .put<OrderDetail>(`/api/orders/${id}`, { ...order, version })
      .pipe(timeout(REQUEST_TIMEOUT_MS));
  }

  cancel(id: number, version: number): Observable<OrderDetail> {
    return this.http
      .post<OrderDetail>(`/api/orders/${id}/cancel`, { version })
      .pipe(timeout(REQUEST_TIMEOUT_MS));
  }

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

export type ConflictCode = 'version_conflict' | 'not_pending' | 'duplicate_reference';

/** Motivo de un 409, o null si el error es otro. */
export function conflictCode(error: unknown): ConflictCode | null {
  return error instanceof HttpErrorResponse && error.status === 409
    ? (error.error?.code ?? null)
    : null;
}
