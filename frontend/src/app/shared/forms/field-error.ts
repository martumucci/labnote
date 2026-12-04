import { AbstractControl, ValidationErrors } from '@angular/forms';

/**
 * The message to show under a form field: its own validation error once the user has been through it,
 * otherwise the first error the API reported for it.
 */
export function fieldError(
  control: AbstractControl,
  serverErrors: readonly string[] = [],
): string | null {
  if (control.touched && control.errors) {
    return validationMessage(control.errors);
  }

  return serverErrors[0] ?? null;
}

function validationMessage(errors: ValidationErrors): string {
  if (errors['required']) {
    return 'This field is required.';
  }

  if (errors['email']) {
    return 'Enter a valid email address.';
  }

  if (errors['minlength']) {
    return `Use at least ${errors['minlength'].requiredLength} characters.`;
  }

  if (errors['maxlength']) {
    return `Use at most ${errors['maxlength'].requiredLength} characters.`;
  }

  return 'This value is not valid.';
}
