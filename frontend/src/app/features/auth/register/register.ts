import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthStore } from '../../../core/auth/auth.store';
import { fieldError } from '../../../shared/forms/field-error';
import { PasswordToggle } from '../../../shared/ui/password-toggle';
import {
  EMAIL_MAX_LENGTH,
  EMAIL_MESSAGES,
  EMAIL_PATTERN,
  PASSWORD_REQUIREMENTS,
  PASSWORD_REQUIRED_MESSAGE,
} from '../registration-rules';
import { toInternalUrl } from '../return-url';

/** Fails while the password misses any requirement. The checklist under the field says which. */
const passwordPolicy: ValidatorFn = (control) =>
  control.value === '' || PASSWORD_REQUIREMENTS.every(({ isMet }) => isMet(control.value))
    ? null
    : { passwordPolicy: true };

/**
 * Fails the form while the confirmation differs from the password. It is the form's check rather
 * than the field's, so changing either of the two is enough to run it again.
 */
const passwordsMatch: ValidatorFn = (form) =>
  form.get('password')?.value === form.get('confirmPassword')?.value
    ? null
    : { passwordMismatch: true };

@Component({
  selector: 'app-register',
  imports: [PasswordToggle, ReactiveFormsModule, RouterLink],
  templateUrl: './register.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Register {
  /** The page the auth guard turned the visitor away from, bound from the query string. */
  readonly returnUrl = input('/', { transform: toInternalUrl });

  protected readonly passwordVisible = signal(false);

  protected readonly store = inject(AuthStore);
  private readonly router = inject(Router);

  // Email and password have the same checks, in the same order, as the API's RegisterRequestValidator.
  // The confirmation exists only here: it guards against a typo and is never sent.
  protected readonly form = inject(NonNullableFormBuilder).group(
    {
      email: [
        '',
        [
          Validators.required,
          Validators.maxLength(EMAIL_MAX_LENGTH),
          Validators.pattern(EMAIL_PATTERN),
        ],
      ],
      password: ['', [Validators.required, passwordPolicy]],
      confirmPassword: ['', Validators.required],
    },
    { validators: passwordsMatch },
  );

  constructor() {
    this.store.clearError();

    // Registering signs the user in. Also covers opening this page while already signed in.
    effect(() => {
      if (this.store.isAuthenticated()) {
        this.router.navigateByUrl(this.returnUrl());
      }
    });
  }

  protected emailError(): string | null {
    return fieldError(
      this.form.controls.email,
      this.store.error()?.fieldErrors['email'],
      EMAIL_MESSAGES,
    );
  }

  /** What to say about the password besides the checklist: that it is missing, or the API's own errors. */
  protected passwordErrors(): readonly string[] {
    const password = this.form.controls.password;

    if (password.touched && password.hasError('required')) {
      return [PASSWORD_REQUIRED_MESSAGE];
    }

    return this.store.error()?.fieldErrors['password'] ?? [];
  }

  protected confirmPasswordError(): string | null {
    const confirmPassword = this.form.controls.confirmPassword;

    if (!confirmPassword.touched) {
      return null;
    }

    if (confirmPassword.hasError('required')) {
      return 'Confirm your password.';
    }

    return this.form.hasError('passwordMismatch') ? 'Passwords do not match.' : null;
  }

  /** The password requirements and whether each is met. The upper limit only shows once exceeded. */
  protected passwordChecklist(): { code: string; rule: string; met: boolean }[] {
    const password = this.form.controls.password.value;

    return PASSWORD_REQUIREMENTS.map(({ code, rule, isMet }) => ({
      code,
      rule,
      met: isMet(password),
    })).filter(({ code, met }) => code !== 'PasswordTooLong' || !met);
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { email, password } = this.form.getRawValue();

    this.store.register({ email, password });
  }
}
