import { Component, input } from '@angular/core';

@Component({
  selector: 'app-product-brand',
  host: { '[class.inverse]': 'inverse()' },
  template: `
    <span class="mark">
      <img [src]="inverse() ? 'icons/brand-check-dark.svg' : 'icons/brand-check.svg'"
        width="20" height="20" alt="" />
    </span>
    <span>Task Manager</span>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: 10px;
      font: 700 17px/1.4 var(--font-heading);
    }
    .mark {
      display: grid;
      place-items: center;
      flex: none;
      width: 36px;
      height: 36px;
      border-radius: 9px;
      background: var(--accent);
    }
    :host(.inverse) { color: var(--surface); }
    :host(.inverse) .mark { background: var(--lime); }
    @media (max-width: 720px) {
      :host { font-size: 15px; }
      .mark { width: 31px; height: 31px; }
    }
  `,
})
export class ProductBrand {
  readonly inverse = input(false);
}
