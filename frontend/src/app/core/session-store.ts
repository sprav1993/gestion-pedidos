import { Injectable, signal } from '@angular/core';

const SESSION_KEY = 'orders.session';

/** Lo que devuelve la API al ingresar. Sirve para mostrar datos: quien autoriza es la API. */
export interface Session {
  accessToken: string;
  customerId: number;
  fullName: string;
}

/** Guarda la sesión mientras la pestaña esté abierta. */
@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly _session = signal(readSession());
  readonly session = this._session.asReadonly();

  start(session: Session): void {
    sessionStorage.setItem(SESSION_KEY, JSON.stringify(session));
    this._session.set(session);
  }

  end(): void {
    sessionStorage.removeItem(SESSION_KEY);
    this._session.set(null);
  }
}

function readSession(): Session | null {
  try {
    return JSON.parse(sessionStorage.getItem(SESSION_KEY) ?? 'null');
  } catch {
    return null;
  }
}
