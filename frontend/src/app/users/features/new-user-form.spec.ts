import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { NewUserForm } from './new-user-form';

describe('NewUserForm', () => {
  let fixture: ComponentFixture<NewUserForm>;
  let api: HttpTestingController;
  let element: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(NewUserForm);
    api = TestBed.inject(HttpTestingController);
    element = fixture.nativeElement;
    await fixture.whenStable();
  });

  afterEach(() => api.verify());

  async function create(fields: Record<string, string>): Promise<void> {
    for (const [id, value] of Object.entries(fields)) {
      const field = element.querySelector<HTMLInputElement>(`#${id}`)!;
      field.value = value;
      field.dispatchEvent(new Event('input'));
    }
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  const valid = {
    fullName: 'Ana Pérez',
    username: 'ana.perez',
    password: 'secreta',
    customerId: '17',
  };

  it('crea el usuario y limpia la contraseña de la pantalla', async () => {
    await create(valid);
    const request = api.expectOne('/api/users');
    expect(request.request.body).toEqual({ ...valid, customerId: 17 });
    request.flush({ id: 4, ...valid, customerId: 17, role: 'Customer' });
    await fixture.whenStable();

    expect(element.textContent).toContain('ya puede ingresar');
    expect(element.querySelector<HTMLInputElement>('#password')!.value).toBe('');
  });

  it('oculta la contraseña hasta que se pide verla', () => {
    const password = element.querySelector<HTMLInputElement>('#password')!;
    expect(password.type).toBe('password');
    element.querySelector<HTMLButtonElement>('app-password-toggle button')!.click();
    expect(password.type).toBe('text');
  });

  it('avisa si el usuario ya existe y conserva los datos', async () => {
    await create(valid);
    api.expectOne('/api/users').flush(null, { status: 409, statusText: 'Conflict' });
    await fixture.whenStable();

    expect(element.textContent).toContain('Ese usuario ya existe');
    expect(element.querySelector<HTMLInputElement>('#username')!.value).toBe('ana.perez');
  });

  it.each([
    ['username', 'a b', 'al menos 3 letras'],
    ['password', '12345', 'al menos 6 caracteres'],
    ['customerId', '0', 'mayor que 0'],
  ])('no envía un dato inválido: %s', async (field, value, message) => {
    await create({ ...valid, [field]: value });
    api.expectNone('/api/users');
    expect(element.textContent).toContain(message);
  });
});
