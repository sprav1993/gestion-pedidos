import { httpResource } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { AppHeader } from '../core/app-header';
import { ChangePasswordForm } from './change-password-form';
import { NewUserForm } from './new-user-form';
import { User } from './user';

@Component({
  selector: 'app-users-page',
  imports: [AppHeader, ChangePasswordForm, NewUserForm],
  templateUrl: './users-page.html',
  styleUrl: './users-page.css',
})
export class UsersPage {
  protected readonly users = httpResource<User[]>(() => '/api/users');
  protected readonly createdId = signal<number | null>(null);
  /** Usuario cuya contraseña se está cambiando. */
  protected readonly selected = signal<User | null>(null);

  protected showCreated(user: User): void {
    this.createdId.set(user.id);
    this.users.reload();
  }
}
