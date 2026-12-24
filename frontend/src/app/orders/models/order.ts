export interface Order {
  id: number;
  reference: string;
  total: number;
  status: 'Pending' | 'Processed';
  createdAt: string;
}

export interface OrderPage {
  items: Order[];
  hasMore: boolean;
}

export interface OrderQuery {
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
