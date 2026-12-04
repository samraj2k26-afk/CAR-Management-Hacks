import { Component, inject, signal, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Api, problem } from './api';
import { Person, SEVERITIES, SOURCES, SOURCE_LABEL } from './models';

@Component({
  selector: 'app-car-new',
  imports: [FormsModule],
  template: `
    <h1>Raise a CAR</h1>
    <p class="muted">Saved as a Draft. Add an owner, approver and due date now or later; they are needed to open it.</p>
    <div role="alert" aria-live="assertive">
      @if (errors().length) { <div class="error"><strong>The CAR was not saved.</strong><ul>@for (e of errors(); track e) { <li>{{ e }}</li> }</ul></div> }
    </div>
    <form class="card" (ngSubmit)="save()">
      <div class="grid">
        <div><label for="title">Title *</label><input id="title" name="title" maxlength="200" required [(ngModel)]="m.title"></div>
        <div><label for="desc">Description *</label><textarea id="desc" name="desc" maxlength="4000" required [(ngModel)]="m.description"></textarea></div>
      </div>
      <div class="grid two" style="margin-top:1rem">
        <div><label for="src">Source *</label><select id="src" name="src" required [(ngModel)]="m.source"><option value="">Choose…</option>@for (s of sources; track s) { <option [value]="s">{{ srcLabel[s] }}</option> }</select></div>
        <div><label for="sev">Severity *</label><select id="sev" name="sev" required [(ngModel)]="m.severity"><option value="">Choose…</option>@for (s of severities; track s) { <option [value]="s">{{ s }}</option> }</select></div>
        <div><label for="plant">Plant *</label><input id="plant" name="plant" required placeholder="Acme Rockets – Plant 1" [(ngModel)]="m.plant"></div>
        <div><label for="line">Line</label><input id="line" name="line" [(ngModel)]="m.line"></div>
        <div><label for="part">Part number</label><input id="part" name="part" [(ngModel)]="m.partNumber"></div>
        <div><label for="due">Due date</label><input id="due" name="due" type="date" [(ngModel)]="m.dueDate"></div>
        <div><label for="own">Owner</label><select id="own" name="own" [(ngModel)]="m.ownerId"><option value="">Not assigned</option>@for (p of owners(); track p.id) { <option [value]="p.id">{{ p.displayName }}</option> }</select></div>
        <div><label for="app">Approver</label><select id="app" name="app" [(ngModel)]="m.approverId"><option value="">Not assigned</option>@for (p of approvers(); track p.id) { <option [value]="p.id">{{ p.displayName }}</option> }</select></div>
      </div>
      <div class="row" style="margin-top:1rem"><button type="submit" [disabled]="busy()">{{ busy() ? 'Saving…' : 'Save as draft' }}</button></div>
    </form>`
})
export class CarNew implements OnInit {
  private api = inject(Api);
  private router = inject(Router);
  sources = SOURCES; severities = SEVERITIES; srcLabel = SOURCE_LABEL;
  m = { title: '', description: '', source: '', severity: '', plant: '', line: '', partNumber: '', ownerId: '', approverId: '', dueDate: '' };
  busy = signal(false);
  errors = signal<string[]>([]);
  owners = signal<Person[]>([]);
  approvers = signal<Person[]>([]);

  ngOnInit() {
    this.api.people().subscribe(p => {
      this.owners.set(p.filter(x => x.roles.includes('Car.Owner') || x.roles.includes('Car.Approver')));
      this.approvers.set(p.filter(x => x.roles.includes('Car.Approver')));
    });
  }

  save() {
    this.busy.set(true); this.errors.set([]);
    const m = this.m;
    const body = {
      title: m.title, description: m.description, source: m.source || null, severity: m.severity || null, plant: m.plant,
      line: m.line || null, partNumber: m.partNumber || null, ownerId: m.ownerId || null, approverId: m.approverId || null, dueDate: m.dueDate || null
    };
    this.api.create(body).subscribe({
      next: c => this.router.navigate(['/cars', c.id]),
      error: e => { this.busy.set(false); this.errors.set(problem(e)); }
    });
  }
}
