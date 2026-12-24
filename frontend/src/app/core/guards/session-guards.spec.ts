import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, RouterStateSnapshot, UrlTree } from '@angular/router';
import { SessionStore } from '../data-access/session-store';
import { Role } from '../models/session';
import { requireRole } from './session-guards';

describe('requireRole', () => {
  afterEach(() => sessionStorage.clear());

  const check = (role: Role) =>
    TestBed.runInInjectionContext(() =>
      requireRole(role)({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    ) as boolean | UrlTree;

  it('envía al ingreso si no hay sesión', () => {
    expect(check('Admin').toString()).toBe('/login');
  });

  it('envía a cada rol a su propia pantalla', () => {
    TestBed.inject(SessionStore).start({
      accessToken: 't',
      role: 'Customer',
      customerId: 15,
      fullName: 'Persona',
    });
    expect(check('Customer')).toBe(true);
    expect(check('Admin').toString()).toBe('/orders');
  });
});
