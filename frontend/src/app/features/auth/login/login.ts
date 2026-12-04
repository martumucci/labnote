import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../../core/auth/auth.store';
import { fieldError } from '../../../shared/forms/field-error';
import { PasswordToggle } from '../../../shared/ui/password-toggle';
import { toInternalUrl } from '../return-url';

@Component({
  selector: 'app-login',
  imports: [PasswordToggle, ReactiveFormsModule, RouterLink],
  templateUrl: './login.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Login {
  /** The page the auth guard turned the visitor away from, bound from the query string. */
  readonly returnUrl = input('/', { transform: toInternalUrl });

  protected readonly passwordVisible = signal(false);

  protected readonly store = inject(AuthStore);
  private readonly router = inject(Router);

  // Like the API, the form only asks for both values: anything else is simply a failed login.
  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', Validators.required],
    password: ['', Validators.required],
  });

  constructor() {
    this.store.clearError();

    // Covers a successful login as well as opening this page while already signed in.
    effect(() => {
      if (this.store.isAuthenticated()) {
        this.router.navigateByUrl(this.returnUrl());
      }
    });
  }

  protected errorFor(field: 'email' | 'password'): string | null {
    return fieldError(this.form.controls[field], this.store.error()?.fieldErrors[field]);
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.store.login(this.form.getRawValue());
  }
}
