import { Component, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  selector: 'app-login',
  styleUrl: './login.component.css',
  templateUrl: './login.component.html',
})
export class LoginComponent {
  public readonly loginForm = new FormGroup({
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
  });

  public readonly passwordVisible = signal(false);
  public readonly submitAttempted = signal(false);
  public readonly announcement = signal('');

  public onSubmit(): void {
    this.submitAttempted.set(true);
    this.announcement.set('');

    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.announcement.set(
      'Authentication is not connected yet. Use the dashboard preview link to review the initiator experience.',
    );
  }

  public onCreateAccount(event: Event): void {
    event.preventDefault();
    this.announcement.set(
      'Create account is not available yet. The registration flow still needs confirmation.',
    );
  }

  public togglePasswordVisibility(): void {
    this.passwordVisible.update((value) => !value);
  }

  public hasError(controlName: 'email' | 'password', errorCode: string): boolean {
    const control = this.loginForm.controls[controlName];
    return control.hasError(errorCode) && this.shouldShowErrors(controlName);
  }

  public shouldShowErrors(controlName: 'email' | 'password'): boolean {
    const control = this.loginForm.controls[controlName];
    return control.invalid && (control.touched || control.dirty || this.submitAttempted());
  }

  public describedBy(controlName: 'email' | 'password'): string | null {
    return this.shouldShowErrors(controlName) ? `${controlName}-error` : null;
  }
}
