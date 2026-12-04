import { Component, inject, signal, OnInit } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { DatePipe } from '@angular/common';
import { Api, Auth, HttpEventType, problem } from './api';
import {
  ACTION_LABEL, ActionInfo, CarDetail, Person, RAIL, SEVERITIES, SOURCES, SOURCE_LABEL, STATUS_LABEL, label
} from './models';

type Form = {
  Title: string; Description: string; Source: string; Severity: string; Plant: string; Line: string; PartNumber: string;
  Owner: string; Approver: string; DueDate: string; ContainmentAction: string; RootCause: string; CorrectiveActionPlan: string; VerificationNotes: string;
};

@Component({
  selector: 'app-car-detail',
  imports: [FormsModule, DatePipe],
  template: `
  @if (c(); as c) {
    <header class="card">
      <div class="row"><h1 style="margin:0">{{ c.number }}</h1>
        <span class="badge st-{{ c.status }}">{{ statusLabel[c.status] }}</span>
        <span class="badge sev-{{ c.severity }}">{{ c.severity }} severity</span>
        @if (c.isOverdue) { <span class="badge overdue">Overdue</span> }</div>
      <p style="margin:.25rem 0 0; font-size:1.15rem">{{ c.title }}</p>
      <p class="muted" style="margin:.25rem 0 0">Raised by {{ c.initiatorName }} on {{ c.createdAt | date: 'yyyy-MM-dd HH:mm' }}@if (c.closedAt) { · Closed {{ c.closedAt | date: 'yyyy-MM-dd HH:mm' }} }</p>
      <ol class="rail" aria-label="Workflow progress">
        @for (s of rail; track s) {
          <li [class.done]="railIndex(c.status) > $index" [class.current]="c.status === s">{{ statusLabel[s] }}@if (c.status === s) { <span class="sr-only"> (current)</span> }</li>
        }
      </ol>
      @if (c.status === 'Cancelled') { <p class="muted" style="margin:.5rem 0 0">This CAR was cancelled and is read-only.</p> }
    </header>

    <div role="alert" aria-live="assertive">
      @if (errors().length) { <div class="error"><ul>@for (e of errors(); track e) { <li>{{ e }}</li> }</ul>
        @if (conflict()) { <button type="button" class="secondary" (click)="reload()">Reload this CAR</button> }</div> }
    </div>
    <div role="status">@if (notice()) { <div class="notice">{{ notice() }}</div> }</div>

    @if (c.allowedActions.length) {
      <section class="card" aria-labelledby="act"><h2 id="act">Actions</h2>
        @if (needsComment(c.allowedActions)) {
          <label for="cm">Comment (required to reject or cancel)</label>
          <textarea id="cm" name="cm" [(ngModel)]="comment" maxlength="2000"></textarea>
        }
        <div class="row" style="margin-top:.75rem">
          @for (a of c.allowedActions; track a.action) {
            <button type="button" [class.danger]="a.action === 'Cancel' || a.action === 'Reject'" [class.secondary]="a.action === 'Cancel' || a.action === 'Reject'"
              [disabled]="busy() || a.missing.length > 0 || (a.requiresComment && !comment.trim())" (click)="act(a)">{{ actionLabel[a.action] }}</button>
          }
        </div>
        @for (a of c.allowedActions; track a.action) {
          @if (a.missing.length) { <p class="hint">To {{ actionLabel[a.action].toLowerCase() }}, fill in and save: {{ missingText(a) }}.</p> }
        }
        @if (dirty()) { <p class="hint">You have unsaved changes. Save them before using an action.</p> }
      </section>
    }

    <section class="card" aria-labelledby="det"><h2 id="det">Details</h2>
      <div class="grid two">
        <div><label for="f-t">Title</label><input id="f-t" name="t" [readonly]="!can('Title')" [(ngModel)]="f.Title"></div>
        <div><label for="f-pl">Plant</label><input id="f-pl" name="pl" [readonly]="!can('Plant')" [(ngModel)]="f.Plant"></div>
        <div><label for="f-so">Source</label><select id="f-so" name="so" [disabled]="!can('Source')" [(ngModel)]="f.Source">@for (s of sources; track s) { <option [value]="s">{{ srcLabel[s] }}</option> }</select></div>
        <div><label for="f-sv">Severity</label><select id="f-sv" name="sv" [disabled]="!can('Severity')" [(ngModel)]="f.Severity">@for (s of severities; track s) { <option [value]="s">{{ s }}</option> }</select></div>
        <div><label for="f-li">Line</label><input id="f-li" name="li" [readonly]="!can('Line')" [(ngModel)]="f.Line"></div>
        <div><label for="f-pn">Part number</label><input id="f-pn" name="pn" [readonly]="!can('PartNumber')" [(ngModel)]="f.PartNumber"></div>
        <div><label for="f-ow">Owner</label><select id="f-ow" name="ow" [disabled]="!can('Owner')" [(ngModel)]="f.Owner"><option value="">Not assigned</option>@for (p of owners(); track p.id) { <option [value]="p.id">{{ p.displayName }}</option> }</select></div>
        <div><label for="f-ap">Approver</label><select id="f-ap" name="ap" [disabled]="!can('Approver')" [(ngModel)]="f.Approver"><option value="">Not assigned</option>@for (p of approvers(); track p.id) { <option [value]="p.id">{{ p.displayName }}</option> }</select></div>
        <div><label for="f-du">Due date</label><input id="f-du" name="du" type="date" [readonly]="!can('DueDate')" [(ngModel)]="f.DueDate"></div>
      </div>
      <div class="grid" style="margin-top:1rem">
        <div><label for="f-d">Description</label><textarea id="f-d" name="d" [readonly]="!can('Description')" [(ngModel)]="f.Description"></textarea></div>
        <div><label for="f-c">Containment action</label><textarea id="f-c" name="c" [readonly]="!can('ContainmentAction')" [(ngModel)]="f.ContainmentAction"></textarea></div>
        <div><label for="f-r">Root cause</label><textarea id="f-r" name="r" [readonly]="!can('RootCause')" [(ngModel)]="f.RootCause"></textarea></div>
        <div><label for="f-p">Corrective action plan</label><textarea id="f-p" name="p" [readonly]="!can('CorrectiveActionPlan')" [(ngModel)]="f.CorrectiveActionPlan"></textarea></div>
        <div><label for="f-v">Verification notes</label><textarea id="f-v" name="v" [readonly]="!can('VerificationNotes')" [(ngModel)]="f.VerificationNotes"></textarea></div>
      </div>
      @if (c.editableFields.length) {
        <div class="row" style="margin-top:1rem"><button type="button" (click)="save()" [disabled]="busy() || !dirty()">Save changes</button>
          <span class="hint">You can edit the fields that are not read-only in this status.</span></div>
      } @else { <p class="hint">All fields are read-only for you in this status.</p> }
    </section>

    @if (c.canReassign) {
      <section class="card" aria-labelledby="re"><h2 id="re">Reassign owner</h2>
        <div class="row"><div style="min-width:16rem"><label for="ro">New owner</label>
          <select id="ro" name="ro" [(ngModel)]="newOwner"><option value="">Choose…</option>@for (p of owners(); track p.id) { <option [value]="p.id">{{ p.displayName }}</option> }</select></div>
          <button type="button" class="secondary" style="align-self:flex-end" [disabled]="!newOwner || newOwner === c.ownerId || busy()" (click)="reassign()">Reassign</button></div>
      </section>
    }

    <section class="card" aria-labelledby="at"><h2 id="at">Attachments</h2>
      @if (c.attachments.length === 0) { <p class="muted">No evidence attached yet.</p> }
      @else {
        <div class="table-wrap"><table><thead><tr><th scope="col">File</th><th scope="col">Size</th><th scope="col">Type</th><th scope="col">Uploaded by</th><th scope="col">Uploaded</th><th scope="col"><span class="sr-only">Actions</span></th></tr></thead>
          <tbody>@for (a of c.attachments; track a.id) {
            <tr><td>{{ a.fileName }}</td><td>{{ size(a.sizeBytes) }}</td><td>{{ a.contentType }}</td><td>{{ a.uploadedByName }}</td><td>{{ a.uploadedAt | date: 'yyyy-MM-dd HH:mm' }}</td>
              <td class="row"><button type="button" class="secondary" (click)="download(a.id, a.fileName)">Download</button>
                @if (a.canRemove) { <button type="button" class="secondary" (click)="removeAtt(a.id, a.fileName)">Remove</button> }</td></tr>
          }</tbody></table></div>
      }
      @if (c.canAddAttachment) {
        <div style="margin-top:1rem"><label for="file">Add a file (JPG, PNG, HEIC, PDF, DOCX, XLSX, PPTX, TXT, CSV; up to 25 MB; 20 files per CAR)</label>
          <input id="file" type="file" #fi accept=".jpg,.jpeg,.png,.heic,.pdf,.docx,.xlsx,.pptx,.txt,.csv" (change)="upload(fi)" [disabled]="uploading() !== null">
          @if (uploading() !== null) { <progress [value]="uploading() ?? 0" max="100" aria-label="Upload progress"></progress><span class="hint">Uploading… {{ uploading() }}%</span> }</div>
      } @else { <p class="hint">Attachments are read-only for you on this CAR.</p> }
    </section>

    <section class="card" aria-labelledby="hi"><h2 id="hi">History</h2>
      @if (c.canComment) {
        <div class="row" style="align-items:flex-end; margin-bottom:1rem"><div style="flex:1; min-width:14rem"><label for="nc">Add a comment</label><input id="nc" name="nc" maxlength="2000" [(ngModel)]="note" (keyup.enter)="addNote()"></div>
          <button type="button" class="secondary" [disabled]="!note.trim() || busy()" (click)="addNote()">Add comment</button></div>
      }
      <ol class="timeline">
        @for (h of c.history; track h.id) {
          <li><div><strong>{{ describe(h) }}</strong></div>
            @if (h.comment) { <div>“{{ h.comment }}”</div> }
            <div class="when">{{ h.userName }} · {{ h.at | date: 'yyyy-MM-dd HH:mm:ss' }}</div></li>
        }
      </ol>
    </section>
  } @else if (loadError()) { <div class="error" role="alert">{{ loadError() }}</div> }
  @else { <p>Loading…</p> }`,
  styles: `.sr-only { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0 0 0 0); white-space: nowrap; }`
})
export class CarDetailPage implements OnInit {
  private api = inject(Api);
  private route = inject(ActivatedRoute);
  auth = inject(Auth);
  id = '';
  c = signal<CarDetail | null>(null);
  loadError = signal('');
  errors = signal<string[]>([]);
  conflict = signal(false);
  notice = signal('');
  busy = signal(false);
  uploading = signal<number | null>(null);
  owners = signal<Person[]>([]);
  approvers = signal<Person[]>([]);
  f: Form = this.blank();
  baseline: Form = this.blank();
  comment = ''; note = ''; newOwner = '';

  rail = RAIL; sources = SOURCES; severities = SEVERITIES; srcLabel = SOURCE_LABEL; statusLabel = STATUS_LABEL; actionLabel = ACTION_LABEL;
  railIndex = (s: string) => RAIL.indexOf(s as never);
  dirty() { return this.changedKeys().length > 0; }

  ngOnInit() {
    this.id = this.route.snapshot.paramMap.get('id')!;
    this.api.people().subscribe(p => {
      this.owners.set(p.filter(x => x.roles.includes('Car.Owner') || x.roles.includes('Car.Approver')));
      this.approvers.set(p.filter(x => x.roles.includes('Car.Approver')));
    });
    this.reload();
  }

  blank(): Form {
    return { Title: '', Description: '', Source: 'InternalAudit', Severity: 'Low', Plant: '', Line: '', PartNumber: '', Owner: '', Approver: '', DueDate: '',
      ContainmentAction: '', RootCause: '', CorrectiveActionPlan: '', VerificationNotes: '' };
  }

  private apply(c: CarDetail) {
    this.c.set(c);
    this.f = {
      Title: c.title, Description: c.description, Source: c.source, Severity: c.severity, Plant: c.plant, Line: c.line ?? '', PartNumber: c.partNumber ?? '',
      Owner: c.ownerId ?? '', Approver: c.approverId ?? '', DueDate: c.dueDate ?? '', ContainmentAction: c.containmentAction ?? '',
      RootCause: c.rootCause ?? '', CorrectiveActionPlan: c.correctiveActionPlan ?? '', VerificationNotes: c.verificationNotes ?? ''
    };
    this.baseline = { ...this.f };
    this.newOwner = '';
    this.comment = '';
    this.busy.set(false);
  }

  can(field: string) { return this.c()?.editableFields.includes(field) ?? false; }
  changedKeys(): (keyof Form)[] { return (Object.keys(this.f) as (keyof Form)[]).filter(k => this.can(k) && this.f[k] !== this.baseline[k]); }
  needsComment(a: ActionInfo[]) { return a.some(x => x.requiresComment); }
  missingText(a: ActionInfo) { return a.missing.map(label).join(', '); }
  size(n: number) { return n >= 1048576 ? (n / 1048576).toFixed(1) + ' MB' : Math.max(1, Math.round(n / 1024)) + ' KB'; }

  describe(h: CarDetail['history'][number]) {
    switch (h.kind) {
      case 'Created': return 'CAR created as Draft';
      case 'Transition': return `Status changed from ${this.statusLabel[h.fromStatus as keyof typeof STATUS_LABEL] ?? h.fromStatus} to ${this.statusLabel[h.toStatus as keyof typeof STATUS_LABEL] ?? h.toStatus}`;
      case 'FieldChanged': return `${label(h.field ?? '')} changed${h.oldValue ? ` from “${this.short(h.oldValue)}”` : ''} to “${this.short(h.newValue ?? '')}”`;
      case 'OwnerReassigned': return `Owner changed${h.oldValue ? ` from ${h.oldValue}` : ''} to ${h.newValue}`;
      case 'AttachmentAdded': return `Attachment added: ${h.newValue}`;
      case 'AttachmentRemoved': return `Attachment removed: ${h.oldValue}`;
      case 'Comment': return 'Comment added';
      case 'SeedImport': return 'Imported from seed data';
      default: return h.kind;
    }
  }
  short(s: string) { return s.length > 80 ? s.slice(0, 80) + '…' : s; }

  private fail(e: unknown) {
    this.busy.set(false);
    this.notice.set('');
    this.errors.set(problem(e));
    this.conflict.set(e instanceof Object && 'status' in e && (e as { status: number }).status === 409);
  }
  private ok(c: CarDetail, msg: string) { this.errors.set([]); this.conflict.set(false); this.apply(c); this.notice.set(msg); }

  reload() {
    this.api.car(this.id).subscribe({
      next: c => { this.errors.set([]); this.conflict.set(false); this.notice.set(''); this.apply(c); },
      error: e => this.loadError.set(problem(e)[0])
    });
  }

  save() {
    const c = this.c()!; const keys = this.changedKeys();
    if (!keys.length) return;
    const body: Record<string, unknown> = { rowVersion: c.rowVersion };
    for (const k of keys) {
      const v = this.f[k];
      const prop = k === 'Owner' ? 'ownerId' : k === 'Approver' ? 'approverId' : k.charAt(0).toLowerCase() + k.slice(1);
      body[prop] = v === '' && (k === 'Owner' || k === 'Approver' || k === 'DueDate') ? null : v;
    }
    this.busy.set(true);
    this.api.update(this.id, body).subscribe({ next: r => this.ok(r, 'Changes saved.'), error: e => this.fail(e) });
  }

  act(a: ActionInfo) {
    this.busy.set(true);
    this.api.transition(this.id, a.action, this.comment, this.c()!.rowVersion).subscribe({
      next: r => this.ok(r, `Done: ${this.actionLabel[a.action]}.`), error: e => this.fail(e)
    });
  }
  reassign() {
    this.busy.set(true);
    this.api.reassign(this.id, this.newOwner, this.c()!.rowVersion).subscribe({ next: r => this.ok(r, 'Owner reassigned.'), error: e => this.fail(e) });
  }
  addNote() {
    if (!this.note.trim()) return;
    this.busy.set(true);
    this.api.comment(this.id, this.note).subscribe({ next: r => { this.note = ''; this.ok(r, 'Comment added.'); }, error: e => this.fail(e) });
  }

  upload(input: HTMLInputElement) {
    const file = input.files?.[0];
    if (!file) return;
    if (file.size > 25 * 1024 * 1024) { this.errors.set(['The file is larger than 25 MB.']); input.value = ''; return; }
    this.uploading.set(0); this.errors.set([]); this.notice.set('');
    this.api.upload(this.id, file).subscribe({
      next: ev => {
        if (ev.type === HttpEventType.UploadProgress && ev.total) this.uploading.set(Math.round((ev.loaded / ev.total) * 100));
        else if (ev.type === HttpEventType.Response && ev.body) { this.uploading.set(null); input.value = ''; this.ok(ev.body, `Added ${file.name}.`); }
      },
      error: e => { this.uploading.set(null); input.value = ''; this.fail(e); }
    });
  }
  download(attId: string, name: string) {
    this.api.download(this.id, attId).subscribe({
      next: blob => { const url = URL.createObjectURL(blob); const a = document.createElement('a'); a.href = url; a.download = name; a.click(); URL.revokeObjectURL(url); },
      error: e => this.fail(e)
    });
  }
  removeAtt(attId: string, name: string) {
    if (!confirm(`Remove ${name}? The file is kept for audit but hidden from the CAR.`)) return;
    this.busy.set(true);
    this.api.removeAttachment(this.id, attId).subscribe({ next: r => this.ok(r, `Removed ${name}.`), error: e => this.fail(e) });
  }
}
