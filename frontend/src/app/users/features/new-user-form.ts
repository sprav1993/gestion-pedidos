import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, output, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { PasswordToggle } from '../../shared/ui/password-toggle';
import { UsersApi } from '../data-access/users-api';
import { MIN_PASSWORD_LENGTH, User } from '../models/user';

@Component({
  selector: 'app-new-user-form',
  imports: [PasswordToggle, ReactiveFormsModule],
  templateUrl: './new-user-form.html',
})
export class NewUserForm {
  private readonly usersApi = inject(UsersApi);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly created = output<User>();

  protected readonly form = this.fb.group({
    fullName: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
    username: ['', [Validators.required, Validators.pattern(/^\s*[A-Za-z0-9._-]{3,50}\s*$/)]],
    password: ['', [Validators.required, Validators.minLength(MIN_PASSWORD_LENGTH)]],
    customerId: ['', [Validators.required, Validators.pattern(/^[1-9]\d{0,8}$/)]],
  });

  protected readonly sending = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly createdUser = signal<User | null>(null);
  protected readonly minPasswordLength = MIN_PASSWORD_LENGTH;

  protected create(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.sending()) return;
    this.sending.set(true);
    this.error.set(null);
    this.createdUser.set(null);

    const { customerId, ...user } = this.form.getRawValue();
    this.usersApi
      .create({ ...user, customerId: Number(customerId) })
      .pipe(finalize(() => this.sending.set(false)))
      .subscribe({
        next: (created) => {
          this.form.reset();
          this.createdUser.set(created);
          this.created.emit(created);
        },
        error: (error: unknown) => {
          const usernameTaken = error instanceof HttpErrorResponse && error.status === 409;
          this.error.set(
            usernameTaken
              ? 'Ese usuario ya existe. Elige otro.'
              : 'No se pudo crear el usuario. Revisa los datos e inténtalo de nuevo.',
          );
        },
      });
  }

  protected isInvalid(name: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[name];
    return control.touched && control.invalid;
  }
}
