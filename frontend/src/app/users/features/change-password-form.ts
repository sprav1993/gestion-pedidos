import { Component, inject, input, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { PasswordToggle } from '../../shared/ui/password-toggle';
import { UsersApi } from '../data-access/users-api';
import { MIN_PASSWORD_LENGTH, User } from '../models/user';

@Component({
  selector: 'app-change-password-form',
  imports: [PasswordToggle, ReactiveFormsModule],
  templateUrl: './change-password-form.html',
  styleUrl: './change-password-form.css',
})
export class ChangePasswordForm {
  private readonly usersApi = inject(UsersApi);

  readonly user = input.required<User>();
  readonly closed = output();

  protected readonly password = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)],
  });
  protected readonly sending = signal(false);
  protected readonly result = signal<'changed' | 'failed' | null>(null);
  protected readonly minPasswordLength = MIN_PASSWORD_LENGTH;

  protected save(event: Event): void {
    event.preventDefault();
    this.password.markAsTouched();
    if (this.password.invalid || this.sending()) return;
    this.sending.set(true);
    this.result.set(null);

    this.usersApi
      .changePassword(this.user().id, this.password.value)
      .pipe(finalize(() => this.sending.set(false)))
      .subscribe({
        next: () => {
          this.password.reset();
          this.result.set('changed');
        },
        error: () => this.result.set('failed'),
      });
  }
}
