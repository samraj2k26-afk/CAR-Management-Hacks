import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ApproverDashboardData } from '../models/approver-dashboard.model';
import { ApproverDashboardService } from './approver-dashboard.service';

describe('ApproverDashboardService', () => {
  let service: ApproverDashboardService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(ApproverDashboardService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('requests the dashboard API and uses preview data only for a missing endpoint', () => {
    let result: ApproverDashboardData | undefined;
    service.getDashboard().subscribe((data) => (result = data));
    http.expectOne('/api/dashboard').flush(null, { status: 404, statusText: 'Not Found' });

    expect(result?.isPreview).toBe(true);
    expect(result?.summary).toEqual({ awaitingVerification: 4, overdueReviews: 1, closed: 26 });
    expect(result?.verificationQueue).toHaveLength(3);
  });

  it('does not hide non-404 API errors', () => {
    let receivedError: unknown;
    service.getDashboard().subscribe({ error: (error: unknown) => (receivedError = error) });
    http.expectOne('/api/dashboard').flush('Server error', { status: 500, statusText: 'Internal Server Error' });

    expect(receivedError).toBeInstanceOf(HttpErrorResponse);
  });
});
