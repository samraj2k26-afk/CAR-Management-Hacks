import { Component, signal } from '@angular/core';
import {
  AbstractControl,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  ValidationErrors,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { RegistrationApiError } from '../models/registration.models';
import { RegistrationService } from '../services/registration.service';

type SignupControlName = 'fullName' | 'email' | 'password' | 'confirmPassword';

const passwordsMatch: ValidatorFn = (control: AbstractControl): ValidationErrors | null => {
  const password = control.get('password')?.value;
  const confirmPassword = control.get('confirmPassword')?.value;
  return password && confirmPassword && password !== confirmPassword ? { passwordMismatch: true } : null;
};

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  selector: 'app-signup',
  styleUrls: ['../app.css', './signup.scss'],
  templateUrl: './signup.html',
})
export class Signup {
  public readonly signupForm = new FormGroup(
    {
      fullName: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, Validators.minLength(2), Validators.maxLength(100)],
      }),
      email: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required, Validators.email],
      }),
      password: new FormControl('', {
        nonNullable: true,
        validators: [
          Validators.required,
          Validators.minLength(8),
          Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$/),
        ],
      }),
      confirmPassword: new FormControl('', {
        nonNullable: true,
        validators: [Validators.required],
      }),
    },
    { validators: passwordsMatch },
  );

  public readonly passwordVisible = signal(false);
  public readonly confirmPasswordVisible = signal(false);
  public readonly submitAttempted = signal(false);
  public readonly isSubmitting = signal(false);
  public readonly statusMessage = signal('');
  public readonly statusType = signal<'success' | 'error' | ''>('');
  public readonly serverFieldErrors = signal<Readonly<Record<string, string>>>({});

  public constructor(private readonly registrationService: RegistrationService) {}

  public onSubmit(): void {
    if (this.isSubmitting()) {
      return;
    }

    this.submitAttempted.set(true);
    this.statusMessage.set('');
    this.statusType.set('');
    this.serverFieldErrors.set({});

    if (this.signupForm.invalid) {
      this.signupForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.registrationService
      .register(this.signupForm.getRawValue())
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: (response) => {
          this.statusType.set('success');
          this.statusMessage.set(
            response.message ?? 'Your request has been submitted. An administrator will review your account.',
          );
          this.signupForm.reset();
          this.submitAttempted.set(false);
        },
        error: (error: unknown) => {
          if (error instanceof RegistrationApiError) {
            this.statusMessage.set(error.message);
            this.serverFieldErrors.set(error.fieldErrors);
          } else {
            this.statusMessage.set('Registration could not be completed. Please try again.');
          }
          this.statusType.set('error');
        },
      });
  }

  public togglePasswordVisibility(field: 'password' | 'confirmPassword'): void {
    if (field === 'password') {
      this.passwordVisible.update((value) => !value);
    } else {
      this.confirmPasswordVisible.update((value) => !value);
    }
  }

  public hasError(controlName: SignupControlName, errorCode: string): boolean {
    const control = this.signupForm.controls[controlName];
    return control.hasError(errorCode) && this.shouldShowErrors(controlName);
  }

  public shouldShowErrors(controlName: SignupControlName): boolean {
    const control = this.signupForm.controls[controlName];
    return control.invalid && (control.touched || control.dirty || this.submitAttempted());
  }

  public serverError(controlName: SignupControlName): string | null {
    return this.serverFieldErrors()[controlName] ?? null;
  }

  public describedBy(controlName: SignupControlName): string | null {
    return this.shouldShowErrors(controlName) || this.serverError(controlName)
      ? `${controlName}-error`
      : null;
  }
}
