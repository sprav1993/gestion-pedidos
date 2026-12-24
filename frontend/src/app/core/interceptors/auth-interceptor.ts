import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { SessionStore } from '../data-access/session-store';

/** Agrega el token a las llamadas a nuestra API y cierra la sesión si el servidor lo rechaza. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const sessionStore = inject(SessionStore);
  const router = inject(Router);
  const token = sessionStore.session()?.accessToken;

  // El token nunca debe viajar a otro dominio.
  if (!token || !req.url.startsWith('/api/')) return next(req);

  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })).pipe(
    tap({
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 401) {
          sessionStore.end();
          void router.navigate(['/login'], { queryParams: { reason: 'expired' } });
        }
      },
    }),
  );
};
