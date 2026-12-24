export type OrderStatus = 'Pending' | 'Processed' | 'Cancelled';

export interface Order {
  id: number;
  reference: string;
  total: number;
  status: OrderStatus;
  createdAt: string;
}

export interface OrderDetail extends Order {
  updatedAt: string | null;
  /** Cambia con cada modificación. Se devuelve al guardar para no pisar un cambio ajeno. */
  version: number;
}

export interface OrderPage {
  items: Order[];
  hasMore: boolean;
}

/** Un texto vacío no filtra. */
export interface OrderFilter {
  status: OrderStatus | '';
  reference: string;
}

export interface OrderQuery extends OrderFilter {
  customerId: number;
  page: number;
  pageSize: number;
}

export interface NewOrder {
  reference: string;
  total: number;
}

export interface RegistrationResult {
  order: Omit<Order, 'status'>;
  /** La API reconoció la clave: es un reintento y no se creó otro pedido. */
  replayed: boolean;
}
