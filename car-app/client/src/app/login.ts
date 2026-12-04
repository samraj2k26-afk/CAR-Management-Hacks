import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Auth, problem } from './api';

@Component({
  selector: 'app-login',
  imports: [FormsModule],
  template: `
    <section class="card" style="max-width: 26rem; margin: 3rem auto" aria-labelledby="t">
      <h1 id="t">Sign in</h1>
      <p class="muted">Corrective Action Requests · local demo</p>
      <div role="alert" aria-live="assertive">
        @if (error().length) { <div class="error">{{ error()[0] }}</div> }
      </div>
      <div class="grid">
        <div><label for="u">User name</label><input id="u" name="u" autocomplete="username" [(ngModel)]="userName" (keyup.enter)="submit()"></div>
        <div><label for="p">Password</label><input id="p" name="p" type="password" autocomplete="current-password" [(ngModel)]="password" (keyup.enter)="submit()"></div>
        <button type="button" (click)="submit()" [disabled]="busy() || !userName || !password">{{ busy() ? 'Signing in…' : 'Sign in' }}</button>
      </div>
    </section>`
})
export class Login {
  private auth = inject(Auth);
  private router = inject(Router);
  userName = ''; password = '';
  busy = signal(false);
  error = signal<string[]>([]);
  submit() {
    this.busy.set(true); this.error.set([]);
    this.auth.login(this.userName, this.password).subscribe({
      next: () => { this.busy.set(false); this.router.navigateByUrl('/dashboard'); },
      error: e => { this.busy.set(false); this.error.set(problem(e)); }
    });
  }
}
