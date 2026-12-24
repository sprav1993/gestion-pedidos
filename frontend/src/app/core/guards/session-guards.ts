import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from '../data-access/session-store';
import { Role, Session } from '../models/session';

/** Primera pantalla de cada rol. */
export const homePath = (session: Session): string =>
  session.role === 'Admin' ? '/users' : '/orders';

// Los guards solo ordenan la navegación. Los datos los protege la API.
export const requireRole =
  (role: Role): CanActivateFn =>
  () => {
    const session = inject(SessionStore).session();
    if (session?.role === role) return true;
    return inject(Router).createUrlTree([session ? homePath(session) : '/login']);
  };

export const requireNoSession: CanActivateFn = () => {
  const session = inject(SessionStore).session();
  return session === null || inject(Router).createUrlTree([homePath(session)]);
};
