import { Role } from '../../core/models/session';

export interface User {
  id: number;
  username: string;
  fullName: string;
  role: Role;
  /** El administrador no tiene cliente. */
  customerId: number | null;
}

export interface NewUser {
  username: string;
  fullName: string;
  password: string;
  customerId: number;
}

export const MIN_PASSWORD_LENGTH = 6;
