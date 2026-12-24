import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionStore } from './session-store';

// Los guards solo ordenan la navegación. Los datos los protege la API.
export const requireSession: CanActivateFn = () =>
  inject(SessionStore).customerId() !== null || inject(Router).createUrlTree(['/login']);

export const requireNoSession: CanActivateFn = () =>
  inject(SessionStore).customerId() === null || inject(Router).createUrlTree(['/orders']);
