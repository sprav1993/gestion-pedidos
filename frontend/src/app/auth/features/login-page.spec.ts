import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { SessionStore } from '../../core/data-access/session-store';
import { Session } from '../../core/models/session';
import { LoginPage } from './login-page';

describe('LoginPage', () => {
  let fixture: ComponentFixture<LoginPage>;
  let api: HttpTestingController;
  let element: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(LoginPage);
    api = TestBed.inject(HttpTestingController);
    element = fixture.nativeElement;
    await fixture.whenStable();
  });

  afterEach(() => {
    api.verify();
    sessionStorage.clear();
  });

  async function login(username: string, password: string): Promise<void> {
    for (const [id, value] of Object.entries({ username, password })) {
      const field = element.querySelector<HTMLInputElement>(`#${id}`)!;
      field.value = value;
      field.dispatchEvent(new Event('input'));
    }
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  it('guarda la sesión y abre los pedidos', async () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const session: Session = {
      accessToken: 'token',
      role: 'Customer',
      customerId: 15,
      fullName: 'Persona Evaluadora',
    };

    await login('evaluador', 'secreta');
    const request = api.expectOne('/api/auth/login');
    expect(request.request.body).toEqual({ username: 'evaluador', password: 'secreta' });
    request.flush(session);

    expect(TestBed.inject(SessionStore).session()).toEqual(session);
    expect(navigate).toHaveBeenCalledWith(['/orders']);
  });

  it('avisa si las credenciales son incorrectas y borra la contraseña', async () => {
    await login('evaluador', 'mala');
    api.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();

    expect(element.textContent).toContain('Usuario o contraseña incorrectos');
    expect(element.querySelector<HTMLInputElement>('#password')!.value).toBe('');
    expect(TestBed.inject(SessionStore).session()).toBeNull();
  });

  it('no envía el formulario incompleto', async () => {
    await login('evaluador', '');
    api.expectNone('/api/auth/login');
    expect(element.textContent).toContain('Escribe tu contraseña');
  });
});
