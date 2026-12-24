import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { authInterceptor } from './auth-interceptor';
import { SessionStore } from '../data-access/session-store';

describe('authInterceptor', () => {
  let http: HttpClient;
  let api: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    TestBed.inject(SessionStore).start({
      accessToken: 'token-de-prueba',
      role: 'Customer',
      customerId: 15,
      fullName: 'Persona Evaluadora',
    });
    http = TestBed.inject(HttpClient);
    api = TestBed.inject(HttpTestingController);
  });

  afterEach(() => sessionStorage.clear());

  it('agrega el token a las llamadas a la API', () => {
    http.get('/api/orders').subscribe();
    const { request } = api.expectOne('/api/orders');
    expect(request.headers.get('Authorization')).toBe('Bearer token-de-prueba');
  });

  it('no envía el token a otro dominio', () => {
    http.get('https://otro-sitio.com/api/').subscribe();
    const { request } = api.expectOne('https://otro-sitio.com/api/');
    expect(request.headers.has('Authorization')).toBe(false);
  });

  it('cierra la sesión y vuelve al ingreso ante un 401', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    http.get('/api/orders').subscribe({ error: () => undefined });
    api.expectOne('/api/orders').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(TestBed.inject(SessionStore).session()).toBeNull();
    expect(navigate).toHaveBeenCalledWith(['/login'], { queryParams: { reason: 'expired' } });
  });
});
