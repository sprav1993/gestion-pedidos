import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { map, Observable, tap } from 'rxjs';

const TOKEN_KEY = 'orders.token';

@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly http = inject(HttpClient);
  private readonly _token = signal(sessionStorage.getItem(TOKEN_KEY));

  readonly token = this._token.asReadonly();
  /** Sirve para mostrar y armar la URL. Quien autoriza de verdad es la API. */
  readonly customerId = computed(() => readCustomerId(this._token()));

  start(customerId: number, accessCode: string): Observable<void> {
    return this.http.post<{ token: string }>('/api/demo/session', { customerId, accessCode }).pipe(
      tap(({ token }) => {
        sessionStorage.setItem(TOKEN_KEY, token);
        this._token.set(token);
      }),
      map(() => undefined),
    );
  }

  end(): void {
    sessionStorage.removeItem(TOKEN_KEY);
    this._token.set(null);
  }
}

function readCustomerId(token: string | null): number | null {
  try {
    const payload = token!.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    const id = Number(JSON.parse(atob(payload)).customer_id);
    return Number.isInteger(id) && id > 0 ? id : null;
  } catch {
    return null;
  }
}
