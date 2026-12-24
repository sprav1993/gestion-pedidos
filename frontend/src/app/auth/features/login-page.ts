import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApi } from '../../core/data-access/auth-api';
import { homePath } from '../../core/guards/session-guards';
import { SessionStore } from '../../core/data-access/session-store';
import { PasswordToggle } from '../../shared/ui/password-toggle';

@Component({
  selector: 'app-login-page',
  imports: [PasswordToggle, ReactiveFormsModule],
  templateUrl: './login-page.html',
  styleUrl: './login-page.css',
})
export class LoginPage {
  private readonly authApi = inject(AuthApi);
  private readonly sessionStore = inject(SessionStore);
  private readonly router = inject(Router);

  /** Llega desde la URL: /login?reason=expired */
  readonly reason = input<string>();

  protected readonly form = inject(NonNullableFormBuilder).group({
    username: ['', Validators.required],
    password: ['', Validators.required],
  });

  protected readonly sending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected login(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.sending()) return;
    this.sending.set(true);
    this.error.set(null);

    this.authApi
      .login(this.form.getRawValue())
      .pipe(finalize(() => this.sending.set(false)))
      .subscribe({
        next: (session) => {
          this.sessionStore.start(session);
          void this.router.navigate([homePath(session)]);
        },
        error: (error: unknown) => {
          this.form.controls.password.reset();
          this.error.set(toLoginMessage(error));
        },
      });
  }
}

function toLoginMessage(error: unknown): string {
  switch (error instanceof HttpErrorResponse ? error.status : 0) {
    case 401:
      return 'Usuario o contraseña incorrectos.';
    case 429:
      return 'Demasiados intentos. Espera un minuto y vuelve a probar.';
    default:
      return 'El servidor no responde. Puede estar iniciando: espera un minuto y reintenta.';
  }
}
