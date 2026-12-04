import { HttpErrorResponse, HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, of, throwError } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { ApproverDashboardData } from '../models/approver-dashboard.model';

const PREVIEW_DASHBOARD: ApproverDashboardData = {
  summary: {
    awaitingVerification: 4,
    overdueReviews: 1,
    closed: 26,
  },
  verificationQueue: [
    {
      id: 'CAR-2026-0021',
      issueTitle: 'Weld porosity',
      priority: 'High',
      status: 'Verification',
      dueDate: '2026-02-03',
    },
    {
      id: 'CAR-2026-0018',
      issueTitle: 'Weld undercut',
      priority: 'Medium',
      status: 'Verification',
      dueDate: '2026-02-06',
    },
    {
      id: 'CAR-2026-0016',
      issueTitle: 'Painting coverage out of spec',
      priority: 'Low',
      status: 'Verification',
      dueDate: '2026-02-09',
    },
  ],
};

@Injectable({ providedIn: 'root' })
export class ApproverDashboardService {
  private readonly http = inject(HttpClient);

  public getDashboard(): Observable<ApproverDashboardData> {
    return this.http
      .get<ApproverDashboardData>(`${environment.apiBaseUrl}/dashboard`)
      .pipe(
        catchError((error: unknown) => {
          if (error instanceof HttpErrorResponse && error.status === 404) {
            return of({ ...PREVIEW_DASHBOARD, isPreview: true });
          }

          return throwError(() => error);
        }),
      );
  }
}
