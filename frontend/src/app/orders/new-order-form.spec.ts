import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { NewOrderForm } from './new-order-form';

describe('NewOrderForm', () => {
  let fixture: ComponentFixture<NewOrderForm>;
  let api: HttpTestingController;
  let element: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(NewOrderForm);
    api = TestBed.inject(HttpTestingController);
    element = fixture.nativeElement;
    await fixture.whenStable();
  });

  afterEach(() => api.verify());

  async function register(reference: string, total: string): Promise<void> {
    for (const [id, value] of [
      ['reference', reference],
      ['total', total],
    ]) {
      const field = element.querySelector<HTMLInputElement>(`#${id}`)!;
      field.value = value;
      field.dispatchEvent(new Event('input'));
    }
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  }

  const expectRequest = (): TestRequest => api.expectOne('/api/orders');
  const keyOf = (s: TestRequest) => s.request.headers.get('Idempotency-Key');
  const createdOrder = { id: 1, reference: 'REF-1', total: 50, createdAt: '2026-01-01T00:00:00Z' };

  it('reintenta con la misma clave cuando no hubo respuesta', async () => {
    await register('REF-1', '50');
    const first = expectRequest();
    first.error(new ProgressEvent('error'));
    await fixture.whenStable();
    expect(element.textContent).toContain('No recibimos respuesta');

    await register('REF-1', '50');
    const second = expectRequest();
    expect(keyOf(second)).toBe(keyOf(first));
    second.flush(createdOrder, { headers: { 'Idempotency-Replayed': 'true' } });
    await fixture.whenStable();
    expect(element.textContent).toContain('No se duplicó');
  });

  it('usa otra clave si cambian los datos', async () => {
    await register('REF-1', '50');
    const first = expectRequest();
    first.error(new ProgressEvent('error'));
    await register('REF-1', '60');
    expect(keyOf(expectRequest())).not.toBe(keyOf(first));
  });

  it('usa otra clave después de un rechazo', async () => {
    await register('REF-1', '50');
    const first = expectRequest();
    first.flush(null, { status: 409, statusText: 'Conflict' });
    await fixture.whenStable();
    expect(element.textContent).toContain('Ya tienes un pedido con esa referencia');

    await register('REF-1', '50');
    expect(keyOf(expectRequest())).not.toBe(keyOf(first));
  });

  it('envía una sola vez aunque se pulse dos veces', async () => {
    await register('REF-1', '50');
    await register('REF-1', '50');
    expectRequest(); // expectOne falla si hubo más de una.
  });

  it.each([
    ['', '50', 'Escribe una referencia'],
    ['   ', '50', 'Escribe una referencia'],
    ['REF-1', '0', 'mayor que 0'],
    ['REF-1', '10.999', 'dos decimales'],
  ])('no envía datos inválidos: "%s", "%s"', async (reference, total, message) => {
    await register(reference, total);
    api.expectNone('/api/orders');
    expect(element.textContent).toContain(message);
  });
});
