import { Component, inject, signal } from '@angular/core';
import { AppHeader } from '../../shared/ui/app-header';
import { UsersApi } from '../data-access/users-api';
import { User } from '../models/user';
import { ChangePasswordForm } from './change-password-form';
import { NewUserForm } from './new-user-form';

@Component({
  selector: 'app-users-page',
  imports: [AppHeader, ChangePasswordForm, NewUserForm],
  templateUrl: './users-page.html',
  styleUrl: './users-page.css',
})
export class UsersPage {
  protected readonly users = inject(UsersApi).list();
  protected readonly createdId = signal<number | null>(null);
  /** Usuario cuya contraseña se está cambiando. */
  protected readonly selected = signal<User | null>(null);

  protected showCreated(user: User): void {
    this.createdId.set(user.id);
    this.users.reload();
  }
}
