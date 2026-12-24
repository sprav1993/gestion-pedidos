import { Routes } from '@angular/router';
import { requireNoSession, requireRole } from './core/session-guards';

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
    canActivate: [requireRole('Customer')],
    loadComponent: () => import('./orders/orders-page').then((m) => m.OrdersPage),
  },
  {
    path: 'users',
    title: 'Usuarios',
    canActivate: [requireRole('Admin')],
    loadComponent: () => import('./users/users-page').then((m) => m.UsersPage),
  },
  { path: '**', redirectTo: 'login' },
];
