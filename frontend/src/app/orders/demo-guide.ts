import { Component, input } from '@angular/core';

/** Explica qué probar en la demo y marca lo que ya se hizo. */
@Component({
  selector: 'app-demo-guide',
  templateUrl: './demo-guide.html',
  styleUrl: './demo-guide.css',
})
export class DemoGuide {
  readonly orderRegistered = input.required<boolean>();
  readonly retryRecognized = input.required<boolean>();
}
