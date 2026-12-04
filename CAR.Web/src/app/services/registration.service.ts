import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Inject, Injectable, InjectionToken } from '@angular/core';
import { catchError, Observable, throwError } from 'rxjs';
import {
  RegistrationApiError,
  RegistrationRequest,
  RegistrationResponse,
} from '../models/registration.models';

export const REGISTRATION_API_URL = new InjectionToken<string>('REGISTRATION_API_URL', {
  providedIn: 'root',
  factory: () => '/api/auth/register',
});

@Injectable({ providedIn: 'root' })
export class RegistrationService {
  public constructor(
    private readonly http: HttpClient,
    @Inject(REGISTRATION_API_URL) private readonly registrationUrl: string,
  ) {}

  public register(request: RegistrationRequest): Observable<RegistrationResponse> {
    return this.http.post<RegistrationResponse>(this.registrationUrl, request).pipe(
      catchError((error: unknown) =>
        throwError(() => this.toRegistrationError(error)),
      ),
    );
  }

  private toRegistrationError(error: unknown): RegistrationApiError {
    if (!(error instanceof HttpErrorResponse)) {
      return new RegistrationApiError('unknown', 'Registration could not be completed. Please try again.');
    }

    if (error.status === 0) {
      return new RegistrationApiError(
        'network',
        'Unable to reach the server. Check your connection and try again.',
      );
    }

    if (error.status === 409) {
      return new RegistrationApiError(
        'duplicate-email',
        'An account with this email address already exists.',
        { email: 'An account with this email address already exists.' },
      );
    }

    if (error.status === 400 || error.status === 422) {
      const fieldErrors = this.readFieldErrors(error.error);
      const message = this.readMessage(error.error) ?? 'Please review your information and try again.';
      return new RegistrationApiError('validation', message, fieldErrors);
    }

    if (error.status >= 500) {
      return new RegistrationApiError(
        'server',
        'The server could not process your request. Please try again later.',
      );
    }

    return new RegistrationApiError(
      'unknown',
      this.readMessage(error.error) ?? 'Registration could not be completed. Please try again.',
    );
  }

  private readFieldErrors(payload: unknown): Record<string, string> {
    if (!this.isRecord(payload) || !this.isRecord(payload['errors'])) {
      return {};
    }

    const fieldErrors: Record<string, string> = {};
    for (const [field, value] of Object.entries(payload['errors'])) {
      const message = Array.isArray(value) ? value.find((item) => typeof item === 'string') : value;
      if (typeof message === 'string') {
        fieldErrors[field.toLowerCase()] = message;
      }
    }

    return fieldErrors;
  }

  private readMessage(payload: unknown): string | null {
    if (!this.isRecord(payload)) {
      return null;
    }

    const message = payload['message'] ?? payload['title'];
    return typeof message === 'string' ? message : null;
  }

  private isRecord(value: unknown): value is Record<string, unknown> {
    return typeof value === 'object' && value !== null && !Array.isArray(value);
  }
}
