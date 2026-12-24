import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { OrderDetail } from '../models/order';
import { OrderDetailPage } from './order-detail-page';

describe('OrderDetailPage', () => {
  let fixture: ComponentFixture<OrderDetailPage>;
  let api: HttpTestingController;
  let element: HTMLElement;

  const order: OrderDetail = {
    id: 7,
    reference: 'REF-1',
    total: 50,
    status: 'Pending',
    createdAt: '2026-01-01T00:00:00Z',
    updatedAt: null,
    version: 100,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    fixture = TestBed.createComponent(OrderDetailPage);
    fixture.componentRef.setInput('id', '7');
    api = TestBed.inject(HttpTestingController);
    element = fixture.nativeElement;
    TestBed.tick();
  });

  afterEach(() => api.verify());

  async function load(data: OrderDetail): Promise<void> {
    api.expectOne({ method: 'GET', url: '/api/orders/7' }).flush(data);
    await fixture.whenStable();
  }

  function click(text: string): void {
    const buttons = [...element.querySelectorAll('button')];
    buttons.find((button) => button.textContent!.includes(text))!.click();
    TestBed.tick();
  }

  it('guarda con la versión que vio el usuario y conserva la nueva', async () => {
    await load(order);
    click('Guardar cambios');
    const first = api.expectOne({ method: 'PUT', url: '/api/orders/7' });
    expect(first.request.body).toEqual({ reference: 'REF-1', total: 50, version: 100 });
    first.flush({ ...order, version: 101 });
    await fixture.whenStable();
    expect(element.textContent).toContain('Cambios guardados');

    click('Guardar cambios');
    expect(api.expectOne('/api/orders/7').request.body.version).toBe(101);
  });

  it('ante un conflicto avisa y permite cargar el pedido actual', async () => {
    await load(order);
    click('Guardar cambios');
    api
      .expectOne('/api/orders/7')
      .flush({ code: 'version_conflict' }, { status: 409, statusText: 'Conflict' });
    await fixture.whenStable();
    expect(element.textContent).toContain('Alguien cambió este pedido');

    click('Cargar el pedido actual');
    await load({ ...order, total: 80, version: 101 });
    expect(element.querySelector<HTMLInputElement>('#total')!.value).toBe('80');
    expect(element.textContent).not.toContain('Alguien cambió este pedido');
  });

  it('pide confirmación antes de anular', async () => {
    await load(order);
    click('Anular pedido');
    api.expectNone('/api/orders/7/cancel');
    click('Sí, anular');
    api.expectOne('/api/orders/7/cancel').flush({ ...order, status: 'Cancelled', version: 101 });
    await fixture.whenStable();
    expect(element.textContent).toContain('Anulado');
    expect(element.querySelector('form')).toBeNull();
  });
});
