import { Routes } from '@angular/router';
import { requireNoSession, requireRole } from './core/guards/session-guards';

export const routes: Routes = [
  {
    path: 'login',
    title: 'Ingresar',
    canActivate: [requireNoSession],
    loadComponent: () => import('./auth/features/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'orders',
    title: 'Pedidos',
    canActivate: [requireRole('Customer')],
    loadComponent: () => import('./orders/features/orders-page').then((m) => m.OrdersPage),
  },
  {
    path: 'orders/:id',
    title: 'Detalle del pedido',
    canActivate: [requireRole('Customer')],
    loadComponent: () =>
      import('./orders/features/order-detail-page').then((m) => m.OrderDetailPage),
  },
  {
    path: 'users',
    title: 'Usuarios',
    canActivate: [requireRole('Admin')],
    loadComponent: () => import('./users/features/users-page').then((m) => m.UsersPage),
  },
  { path: '**', redirectTo: 'login' },
];
