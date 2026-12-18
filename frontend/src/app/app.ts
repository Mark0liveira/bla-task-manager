import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `
    <header class="site-header">
      <span class="product-mark" aria-hidden="true">✓</span>
      <span>Task Manager</span>
    </header>
    <main id="main"><router-outlet /></main>
  `,
})
export class App {}
