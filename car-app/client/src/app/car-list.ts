import { Component, inject, signal, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Api, problem } from './api';
import { CarListItem, SEVERITIES, STATUSES, STATUS_LABEL, Paged } from './models';

@Component({
  selector: 'app-car-list',
  imports: [FormsModule, RouterLink],
  template: `
    <h1>All CARs</h1>
    <form class="card" (ngSubmit)="apply()" aria-label="Filters">
      <div class="grid two">
        <div><label for="q">Search</label><input id="q" name="q" [(ngModel)]="q" placeholder="Number, title or part number"></div>
        <div><label for="st">Status</label><select id="st" name="st" [(ngModel)]="status"><option value="">Any</option>@for (s of statuses; track s) { <option [value]="s">{{ label[s] }}</option> }</select></div>
        <div><label for="sv">Severity</label><select id="sv" name="sv" [(ngModel)]="severity"><option value="">Any</option>@for (s of severities; track s) { <option [value]="s">{{ s }}</option> }</select></div>
        <div><label for="pl">Plant</label><input id="pl" name="pl" [(ngModel)]="plant" placeholder="Exact plant name"></div>
        <div><label for="so">Sort by</label><select id="so" name="so" [(ngModel)]="sort">
          <option value="">Newest first</option><option value="created">Oldest first</option><option value="dueDate">Due date, earliest first</option><option value="-dueDate">Due date, latest first</option></select></div>
        <div><label><input type="checkbox" name="ov" [(ngModel)]="overdue"> Overdue only</label></div>
      </div>
      <div class="row" style="margin-top:.75rem"><button type="submit">Apply filters</button><button type="button" class="secondary" (click)="reset()">Clear</button></div>
    </form>
    @if (error()) { <div class="error" role="alert">{{ error() }}</div> }
    <section class="card" aria-live="polite">
      @if (data(); as r) {
        <p class="muted">{{ r.total }} CAR(s)</p>
        @if (r.items.length === 0) { <p>No CARs match these filters. Clear the filters or <a routerLink="/cars/new">raise a CAR</a>.</p> }
        @else {
          <div class="table-wrap"><table>
            <caption class="muted" style="text-align:left">CARs, page {{ r.page }}</caption>
            <thead><tr><th scope="col">Number</th><th scope="col">Title</th><th scope="col">Status</th><th scope="col">Severity</th><th scope="col">Owner</th><th scope="col">Due</th></tr></thead>
            <tbody>@for (c of r.items; track c.id) {
              <tr><td><a [routerLink]="['/cars', c.id]">{{ c.number }}</a></td><td>{{ c.title }}</td>
                <td><span class="badge st-{{ c.status }}">{{ label[c.status] }}</span></td>
                <td><span class="badge sev-{{ c.severity }}">{{ c.severity }}</span></td>
                <td>{{ c.ownerName ?? '—' }}</td>
                <td>{{ c.dueDate ?? '—' }} @if (c.isOverdue) { <span class="badge overdue">Overdue</span> }</td></tr>
            }</tbody></table></div>
          <div class="row" style="margin-top:1rem">
            <button type="button" class="secondary" [disabled]="page <= 1" (click)="go(page - 1)">Previous</button>
            <span>Page {{ page }} of {{ pages(r) }}</span>
            <button type="button" class="secondary" [disabled]="page >= pages(r)" (click)="go(page + 1)">Next</button>
          </div>
        }
      }
    </section>`
})
export class CarList implements OnInit {
  private api = inject(Api);
  private route = inject(ActivatedRoute);
  data = signal<Paged<CarListItem> | null>(null);
  error = signal('');
  statuses = STATUSES; severities = SEVERITIES; label = STATUS_LABEL;
  q = ''; status = ''; severity = ''; plant = ''; sort = ''; overdue = false; page = 1; readonly pageSize = 15;

  ngOnInit() {
    const p = this.route.snapshot.queryParamMap;
    this.status = p.get('status') ?? ''; this.severity = p.get('severity') ?? ''; this.overdue = p.get('overdue') === 'true';
    this.load();
  }
  pages(r: Paged<CarListItem>) { return Math.max(1, Math.ceil(r.total / r.pageSize)); }
  apply() { this.page = 1; this.load(); }
  reset() { this.q = this.status = this.severity = this.plant = this.sort = ''; this.overdue = false; this.apply(); }
  go(p: number) { this.page = p; this.load(); }
  load() {
    this.api.cars({ status: this.status, severity: this.severity, plant: this.plant, q: this.q, sort: this.sort, overdue: this.overdue, page: this.page, pageSize: this.pageSize })
      .subscribe({ next: r => { this.data.set(r); this.error.set(''); }, error: e => this.error.set(problem(e)[0]) });
  }
}
