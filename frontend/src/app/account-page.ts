import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { displayError, TaskApi } from './task-api';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  template: `
    <section class="auth-panel panel">
      <h1>{{ registering ? 'Create an account' : 'Sign in' }}</h1>
      <form [formGroup]="form" (ngSubmit)="submit()">
        @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
        <label for="email">Email</label>
        <input id="email" type="email" formControlName="email" autocomplete="email" required />
        @if (showError('email')) { <small class="error">Enter a valid email address.</small> }
        <label for="password">Password</label>
        <input id="password" type="password" formControlName="password"
          [attr.autocomplete]="registering ? 'new-password' : 'current-password'" required />
        @if (showError('password')) {
          <small class="error">
            {{ registering ? 'Use between 12 and 128 characters.' : 'Enter your password.' }}
          </small>
        }
        <button type="submit" [disabled]="busy()">
          {{ busy() ? 'Please wait…' : registering ? 'Create account' : 'Sign in' }}
        </button>
      </form>
      @if (registering) {
        <p>Already have an account? <a routerLink="/login">Sign in</a></p>
      } @else {
        <p>New here? <a routerLink="/register">Create an account</a></p>
      }
    </section>
  `,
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
