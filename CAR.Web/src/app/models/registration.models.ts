export interface RegistrationRequest {
  fullName: string;
  email: string;
  password: string;
  confirmPassword: string;
}

export interface RegistrationResponse {
  message?: string;
  status?: string;
}

export type RegistrationErrorKind =
  | 'duplicate-email'
  | 'validation'
  | 'server'
  | 'network'
  | 'unknown';

export class RegistrationApiError extends Error {
  public constructor(
    public readonly kind: RegistrationErrorKind,
    message: string,
    public readonly fieldErrors: Readonly<Record<string, string>> = {},
  ) {
    super(message);
    this.name = 'RegistrationApiError';
  }
}
