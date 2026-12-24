import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { SessionStore } from '../../core/data-access/session-store';

@Component({
  selector: 'app-header',
  templateUrl: './app-header.html',
  styleUrl: './app-header.css',
})
export class AppHeader {
  private readonly sessionStore = inject(SessionStore);
  private readonly router = inject(Router);

  protected readonly session = this.sessionStore.session;

  protected signOut(): void {
    this.sessionStore.end();
    void this.router.navigate(['/login']);
  }
}
