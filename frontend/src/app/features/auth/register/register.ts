import { ChangeDetectionStrategy, Component, effect, inject, input } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../../core/auth/auth.store';
import { fieldError } from '../../../shared/forms/field-error';
import { toInternalUrl } from '../return-url';

// The same limits the API enforces (backend: AuthConstraints).
const EMAIL_MAX_LENGTH = 256;
const PASSWORD_MIN_LENGTH = 8;
const PASSWORD_MAX_LENGTH = 128;

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './register.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Register {
  /** The page the auth guard turned the visitor away from, bound from the query string. */
  readonly returnUrl = input('/', { transform: toInternalUrl });

  protected readonly passwordMinLength = PASSWORD_MIN_LENGTH;

  protected readonly store = inject(AuthStore);
  private readonly router = inject(Router);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(EMAIL_MAX_LENGTH)]],
    password: [
      '',
      [
        Validators.required,
        Validators.minLength(PASSWORD_MIN_LENGTH),
        Validators.maxLength(PASSWORD_MAX_LENGTH),
      ],
    ],
  });

  constructor() {
    this.store.clearError();

    // Registering signs the user in. Also covers opening this page while already signed in.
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

    this.store.register(this.form.getRawValue());
  }
}
