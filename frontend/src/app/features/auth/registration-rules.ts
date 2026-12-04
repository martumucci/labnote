// The rules the Auth API applies to a registration, kept word for word and rule for rule with
// the backend (RegisterRequestValidator, PasswordPolicy and AuthConstraints).

export const EMAIL_MAX_LENGTH = 256;
export const PASSWORD_MIN_LENGTH = 8;
export const PASSWORD_MAX_LENGTH = 128;

// One run of the characters allowed before the @. It includes +, so plus addressing works.
const LOCAL_ATOM = "[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+";

// One dot-separated part of the domain: letters, digits and hyphens, not starting or ending with a hyphen.
const DOMAIN_LABEL = '[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?';

/**
 * The accepted email format: exactly one @ and no whitespace; before it, 1 to 64 characters in
 * dot-separated runs; after it, one or more domain parts and an extension of 2 to 63 letters.
 */
export const EMAIL_PATTERN = new RegExp(
  `^(?=[^@]{1,64}@)${LOCAL_ATOM}(?:\\.${LOCAL_ATOM})*@(?:${DOMAIN_LABEL}\\.)+[A-Za-z]{2,63}$`,
);

/** What the API says about an email, by the check that failed. */
export const EMAIL_MESSAGES = {
  required: 'Email is required.',
  maxlength: `Email must be at most ${EMAIL_MAX_LENGTH} characters long.`,
  pattern: 'Email must be a valid email address, such as name@example.com.',
};

export const PASSWORD_REQUIRED_MESSAGE = 'Password is required.';

export interface PasswordRequirement {
  /** The API's code for the requirement. */
  code: string;
  /** What the password must do. The API's message is "Password must " followed by this. */
  rule: string;
  isMet: (password: string) => boolean;
}

/** Every requirement, in the order the API reports them. A password is checked exactly as typed. */
export const PASSWORD_REQUIREMENTS: readonly PasswordRequirement[] = [
  {
    code: 'PasswordTooShort',
    rule: `be at least ${PASSWORD_MIN_LENGTH} characters long.`,
    isMet: (password) => password.length >= PASSWORD_MIN_LENGTH,
  },
  {
    code: 'PasswordTooLong',
    rule: `be at most ${PASSWORD_MAX_LENGTH} characters long.`,
    isMet: (password) => password.length <= PASSWORD_MAX_LENGTH,
  },
  {
    code: 'PasswordRequiresUpper',
    rule: 'contain at least one uppercase letter (A-Z).',
    isMet: (password) => /[A-Z]/.test(password),
  },
  {
    code: 'PasswordRequiresLower',
    rule: 'contain at least one lowercase letter (a-z).',
    isMet: (password) => /[a-z]/.test(password),
  },
  {
    code: 'PasswordRequiresDigit',
    rule: 'contain at least one digit (0-9).',
    isMet: (password) => /[0-9]/.test(password),
  },
  {
    // The 32 printable ASCII characters that are neither letters nor digits. A space is not one.
    code: 'PasswordRequiresPunctuation',
    rule: 'contain at least one special character (for example ! @ # $ %).',
    isMet: (password) => /[!-/:-@[-`{-~]/.test(password),
  },
];
