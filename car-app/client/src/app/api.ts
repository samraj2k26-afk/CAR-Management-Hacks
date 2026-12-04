import { HttpClient, HttpErrorResponse, HttpEvent, HttpEventType, HttpInterceptorFn, HttpParams } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { CanActivateFn } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { CarAction, CarDetail, CarListItem, Dashboard, LoginResponse, Me, Paged, Person } from './models';

/** The token lives in memory only (never localStorage), so a page reload signs the user out. */
@Injectable({ providedIn: 'root' })
export class Auth {
  private http = inject(HttpClient);
  private router = inject(Router);
  readonly token = signal<string | null>(null);
  readonly user = signal<Me | null>(null);
  readonly loggedIn = computed(() => this.token() !== null);
  readonly rank = computed(() => ({ None: 0, Initiator: 1, Owner: 2, Approver: 3 }[this.user()?.effectiveRole ?? 'None']));

  login(userName: string, password: string) {
    return this.http.post<LoginResponse>('/auth/login', { userName, password }).pipe(
      tap(r => { this.token.set(r.token); this.user.set(r.user); }));
  }
  logout(navigate = true) {
    this.token.set(null);
    this.user.set(null);
    if (navigate) this.router.navigateByUrl('/login');
  }
}

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(Auth);
  const token = auth.token();
  const authed = token && req.url.startsWith('/api/') ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;
  return next(authed).pipe(tap({
    error: (e: unknown) => { if (e instanceof HttpErrorResponse && e.status === 401 && req.url.startsWith('/api/')) auth.logout(); }
  }));
};

export const authGuard: CanActivateFn = () => {
  const auth = inject(Auth);
  return auth.loggedIn() ? true : inject(Router).createUrlTree(['/login']);
};

/** Turns an RFC 9457 problem response into messages a person can act on. */
export function problem(e: unknown): string[] {
  if (e instanceof HttpErrorResponse) {
    const p = e.error as { title?: string; errors?: Record<string, string[]> } | null;
    if (p?.errors && typeof p.errors === 'object') {
      const msgs = Object.entries(p.errors).flatMap(([k, v]) => k === 'fields' ? [`Fill in: ${v.join(', ')}`] : v);
      if (msgs.length) return msgs;
    }
    if (p?.title) return [p.title];
    if (e.status === 0) return ['Cannot reach the server. Check that the API is running.'];
    if (e.status === 413) return ['The file is too large for the server to accept.'];
    if (e.status === 403) return ['You are not allowed to do this.'];
    return [`Something went wrong (${e.status}).`];
  }
  return ['Something went wrong.'];
}

@Injectable({ providedIn: 'root' })
export class Api {
  private http = inject(HttpClient);
  private base = '/api/v1';

  people() { return this.http.get<Person[]>(`${this.base}/people`); }
  dashboard() { return this.http.get<Dashboard>(`${this.base}/dashboard`); }

  cars(f: { status?: string; severity?: string; plant?: string; overdue?: boolean; q?: string; sort?: string; page: number; pageSize: number }) {
    let p = new HttpParams().set('page', f.page).set('pageSize', f.pageSize);
    for (const [k, v] of Object.entries(f)) if (['status', 'severity', 'plant', 'q', 'sort'].includes(k) && v) p = p.set(k, String(v));
    if (f.overdue) p = p.set('overdue', true);
    return this.http.get<Paged<CarListItem>>(`${this.base}/cars`, { params: p });
  }
  car(id: string) { return this.http.get<CarDetail>(`${this.base}/cars/${id}`); }
  create(body: object) { return this.http.post<CarDetail>(`${this.base}/cars`, body); }
  update(id: string, body: object) { return this.http.put<CarDetail>(`${this.base}/cars/${id}`, body); }
  transition(id: string, action: CarAction, comment: string, rowVersion: string) {
    return this.http.post<CarDetail>(`${this.base}/cars/${id}/transitions`, { action, comment: comment || null, rowVersion });
  }
  reassign(id: string, ownerId: string, rowVersion: string) { return this.http.put<CarDetail>(`${this.base}/cars/${id}/owner`, { ownerId, rowVersion }); }
  comment(id: string, comment: string) { return this.http.post<CarDetail>(`${this.base}/cars/${id}/comments`, { comment }); }
  upload(id: string, file: File): Observable<HttpEvent<CarDetail>> {
    const fd = new FormData();
    fd.append('file', file, file.name);
    return this.http.post<CarDetail>(`${this.base}/cars/${id}/attachments`, fd, { reportProgress: true, observe: 'events' });
  }
  removeAttachment(id: string, attId: string) { return this.http.delete<CarDetail>(`${this.base}/cars/${id}/attachments/${attId}`); }
  download(id: string, attId: string) { return this.http.get(`${this.base}/cars/${id}/attachments/${attId}`, { responseType: 'blob' }); }
  runReminders() { return this.http.post<{ created: number }>(`${this.base}/admin/run-reminders`, {}); }
}

export { HttpEventType };
