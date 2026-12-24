import { HttpClient, httpResource, HttpResourceRef } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable, timeout } from 'rxjs';
import { NewOrder, OrderPage, OrderQuery, RegistrationResult } from '../models/order';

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
      const { customerId, page, pageSize } = current;
      return { url: `/api/customers/${customerId}/orders`, params: { page, pageSize } };
    });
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
