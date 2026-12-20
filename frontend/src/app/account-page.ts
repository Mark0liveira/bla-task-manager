import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ProductBrand } from './product-brand';
import { displayError, TaskApi } from './task-api';

@Component({
  imports: [ReactiveFormsModule, RouterLink, ProductBrand],
  templateUrl: './account-page.html',
  styleUrl: './account-page.css',
})
export class AccountPage {
  private readonly api = inject(TaskApi);
  private readonly router = inject(Router);
  readonly registering = inject(ActivatedRoute).snapshot.data['register'] === true;
  readonly busy = signal(false);
  readonly error = signal('');
  readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    password: ['', this.registering
      ? [Validators.required, Validators.minLength(12), Validators.maxLength(128)]
      : [Validators.required, Validators.maxLength(128)]],
  });

  showError(field: 'email' | 'password') {
    return this.form.controls[field].touched && this.form.controls[field].invalid;
  }

  async submit() {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy()) return;

    this.busy.set(true);
    this.error.set('');
    const credentials = this.form.getRawValue();
    try {
      if (this.registering) {
        await this.api.register(credentials);
        await this.router.navigate(['/login']);
      } else {
        await this.api.login(credentials);
        await this.router.navigate(['/tasks']);
      }
    } catch (error) {
      this.error.set(displayError(error));
    } finally {
      this.busy.set(false);
    }
  }
}
