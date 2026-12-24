export type Role = 'Admin' | 'Customer';

/** Lo que devuelve la API al ingresar. Sirve para mostrar datos: quien autoriza es la API. */
export interface Session {
  accessToken: string;
  role: Role;
  /** El administrador no tiene cliente. */
  customerId: number | null;
  fullName: string;
}

export interface Credentials {
  username: string;
  password: string;
}
