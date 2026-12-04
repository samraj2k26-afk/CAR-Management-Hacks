import { Component, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  selector: 'app-signin',
  styleUrl: '../app.css',
  templateUrl: './signin.html',
})
export class Signin {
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
      'Sign-in is not connected yet. Backend authentication integration is still pending.',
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
