import { Component, inject, signal, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api, Auth, problem } from './api';
import { Dashboard, STATUSES, SEVERITIES, STATUS_LABEL } from './models';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink],
  template: `
    <h1>Dashboard</h1>
    <p class="muted">Open risk across all CARs.</p>
    @if (error()) { <div class="error" role="alert">{{ error() }}</div> }
    @if (d(); as d) {
      <div class="grid two">
        <section class="card"><div class="stat">{{ d.open }}</div><a routerLink="/cars">Open CARs</a><p class="hint">Not Closed or Cancelled, {{ d.total }} in total</p></section>
        <section class="card"><div class="stat" [style.color]="d.overdue ? 'var(--danger)' : 'inherit'">{{ d.overdue }}</div>
          <a routerLink="/cars" [queryParams]="{ overdue: true }">Overdue CARs</a><p class="hint">Due date passed and not Closed or Cancelled</p></section>
      </div>
      <div class="grid two">
        <section class="card" aria-labelledby="bs"><h2 id="bs">By status</h2>
          @for (s of statuses; track s) {
            <div class="meter"><a class="name" routerLink="/cars" [queryParams]="{ status: s }">{{ label[s] }}</a>
              <div class="track" aria-hidden="true"><div class="fill" [style.width.%]="pct(d.byStatus[s], d.total)"></div></div>
              <span class="n">{{ d.byStatus[s] }}</span></div>
          }
        </section>
        <section class="card" aria-labelledby="bv"><h2 id="bv">By severity</h2>
          @for (s of severities; track s) {
            <div class="meter"><a class="name" routerLink="/cars" [queryParams]="{ severity: s }">{{ s }}</a>
              <div class="track" aria-hidden="true"><div class="fill" [style.width.%]="pct(d.bySeverity[s], d.total)"></div></div>
              <span class="n">{{ d.bySeverity[s] }}</span></div>
          }
        </section>
      </div>
      @if (auth.rank() >= 3) {
        <section class="card"><h2>Demo tools</h2>
          <button class="secondary" type="button" (click)="reminders()">Run reminder job now</button>
          @if (msg()) { <span role="status" class="muted"> {{ msg() }}</span> }
          <p class="hint">Queues due-soon and overdue notifications immediately. Available outside production only.</p></section>
      }
    }`
})
export class DashboardPage implements OnInit {
  private api = inject(Api);
  auth = inject(Auth);
  d = signal<Dashboard | null>(null);
  error = signal('');
  msg = signal('');
  statuses = STATUSES; severities = SEVERITIES; label = STATUS_LABEL;
  pct = (n: number, t: number) => (t ? Math.round((n / t) * 100) : 0);
  ngOnInit() { this.api.dashboard().subscribe({ next: d => this.d.set(d), error: e => this.error.set(problem(e)[0]) }); }
  reminders() {
    this.api.runReminders().subscribe({
      next: r => this.msg.set(`${r.created} notification(s) queued.`),
      error: e => this.msg.set(problem(e)[0])
    });
  }
}
