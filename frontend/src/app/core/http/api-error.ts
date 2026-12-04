import { HttpErrorResponse } from '@angular/common/http';

/** The RFC 9457 body both APIs answer every error with. Validation failures add `errors`. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

/** A failed request, reduced to what the UI shows. */
export interface ApiError {
  /** The HTTP status, or 0 when no response arrived. */
  status: number;
  message: string;
  /** Validation messages by field, keyed like the request's JSON properties (`email`, `dueDate`). */
  fieldErrors: Partial<Record<string, string[]>>;
}

const UNREACHABLE_MESSAGE = 'Unable to reach the server. Check your connection and try again.';
const UNEXPECTED_MESSAGE = 'Something went wrong. Please try again.';

export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: 0, message: UNEXPECTED_MESSAGE, fieldErrors: {} };
  }

  if (error.status === 0) {
    return { status: 0, message: UNREACHABLE_MESSAGE, fieldErrors: {} };
  }

  // Anything else (a proxy's plain-text error, an empty body) is not a ProblemDetails.
  const problem: ProblemDetails =
    typeof error.error === 'object' && error.error !== null ? error.error : {};

  return {
    status: error.status,
    message: problem.detail ?? problem.title ?? UNEXPECTED_MESSAGE,
    fieldErrors: toFieldErrors(problem.errors ?? {}),
  };
}

// The backend keys validation errors by C# property name ("Email"); forms use the JSON name ("email").
function toFieldErrors(errors: Record<string, string[]>): Record<string, string[]> {
  return Object.fromEntries(
    Object.entries(errors).map(([field, messages]) => [
      field.charAt(0).toLowerCase() + field.slice(1),
      messages,
    ]),
  );
}
