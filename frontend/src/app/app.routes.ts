import { Routes } from '@angular/router';
import { requireSession, requireNoSession } from './core/session-guards';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Ingresar',
    canActivate: [requireNoSession],
    loadComponent: () => import('./login/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'orders',
    title: 'Pedidos',
    canActivate: [requireSession],
    loadComponent: () => import('./orders/orders-page').then((m) => m.OrdersPage),
  },
  { path: '**', redirectTo: 'orders' },
];
