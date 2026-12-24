import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { DEMO_CUSTOMERS } from '../core/demo-customers';
import { SessionStore } from '../core/session-store';

@Component({
  selector: 'app-login-page',
  templateUrl: './login-page.html',
  styleUrl: './login-page.css',
})
export class LoginPage {
  private readonly session = inject(SessionStore);
  private readonly router = inject(Router);

  /** Llega desde la URL: /login?reason=expired */
  readonly reason = input<string>();

  protected readonly customers = DEMO_CUSTOMERS;
  protected readonly signingIn = signal(false);
  protected readonly needsAccessCode = signal(false);
  protected readonly error = signal<string | null>(null);

  protected signIn(customerId: number, accessCode: string): void {
    if (this.signingIn()) return;
    this.signingIn.set(true);
    this.error.set(null);

    this.session
      .start(customerId, accessCode)
      .pipe(finalize(() => this.signingIn.set(false)))
      .subscribe({
        next: () => void this.router.navigate(['/orders']),
        error: (error: unknown) => this.showError(error, accessCode),
      });
  }

  private showError(error: unknown, accessCode: string): void {
    const status = error instanceof HttpErrorResponse ? error.status : 0;
    if (status === 403) {
      this.needsAccessCode.set(true);
      this.error.set(
        accessCode
          ? 'El código no es correcto.'
          : 'Escribe el código de acceso y elige un cliente.',
      );
    } else if (status === 429) {
      this.error.set('Demasiados intentos. Espera un minuto y vuelve a probar.');
    } else {
      this.error.set('La API no responde. Puede estar iniciando: espera un minuto y reintenta.');
    }
  }
}
