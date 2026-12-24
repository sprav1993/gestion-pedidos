import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { SessionStore } from '../../core/data-access/session-store';
import { OrdersPage } from './orders-page';

describe('OrdersPage', () => {
  let fixture: ComponentFixture<OrdersPage>;
  let api: HttpTestingController;
  let element: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    TestBed.inject(SessionStore).start({
      accessToken: 't',
      role: 'Customer',
      customerId: 15,
      fullName: 'Persona',
    });
    fixture = TestBed.createComponent(OrdersPage);
    api = TestBed.inject(HttpTestingController);
    element = fixture.nativeElement;
    TestBed.tick();
  });

  afterEach(() => {
    vi.useRealTimers();
    api.verify();
    sessionStorage.clear();
  });

  const expectOrders = () => api.expectOne((request) => request.url === '/api/customers/15/orders');

  it('avisa cuando todavía no hay pedidos', async () => {
    expect(element.textContent).toContain('Cargando pedidos');
    expectOrders().flush({ items: [], hasMore: false });
    await fixture.whenStable();
    expect(element.textContent).toContain('Aún no tienes pedidos');
  });

  it('permite reintentar si la carga falla', async () => {
    expectOrders().error(new ProgressEvent('error'));
    await fixture.whenStable();
    element.querySelector<HTMLButtonElement>('[role=alert] button')!.click();
    TestBed.tick();
    expectOrders().flush({ items: [], hasMore: false });
    await fixture.whenStable();
    expect(element.querySelector('[role=alert]')).toBeNull();
  });
});
