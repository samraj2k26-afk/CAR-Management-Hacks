import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Auth } from './api';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <a class="skip" href="#content">Skip to content</a>
    <header class="bar">
      <span class="brand">CAR</span>
      @if (auth.loggedIn()) {
        <nav aria-label="Main" class="row">
          <a routerLink="/dashboard" routerLinkActive="active">Dashboard</a>
          <a routerLink="/cars" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">All CARs</a>
          @if (auth.rank() >= 1) { <a routerLink="/cars/new" routerLinkActive="active">Raise a CAR</a> }
        </nav>
        <span class="spacer"></span>
        <span>{{ auth.user()?.displayName }} · {{ auth.user()?.effectiveRole }}</span>
        <button class="secondary" type="button" (click)="auth.logout()">Sign out</button>
      }
    </header>
    <main id="content" tabindex="-1"><router-outlet /></main>
  `
})
export class App { auth = inject(Auth); }
