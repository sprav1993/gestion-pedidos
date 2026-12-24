import { Component, input, signal } from '@angular/core';

/** Muestra u oculta la contraseña del campo que recibe. El campo empieza oculto. */
@Component({
  selector: 'app-password-toggle',
  template: `
    <button
      type="button"
      aria-label="Mostrar contraseña"
      [attr.aria-pressed]="visible()"
      (click)="toggle()"
    >
      {{ visible() ? 'Ocultar' : 'Mostrar' }}
    </button>
  `,
})
export class PasswordToggle {
  readonly field = input.required<HTMLInputElement>();
  protected readonly visible = signal(false);

  protected toggle(): void {
    this.visible.update((visible) => !visible);
    this.field().type = this.visible() ? 'text' : 'password';
  }
}
