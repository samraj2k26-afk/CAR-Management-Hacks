import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { ApproverDashboardData } from '../../models/approver-dashboard.model';
import { ApproverDashboardService } from '../../services/approver-dashboard.service';
import { ApproverDashboardComponent } from './approver-dashboard.component';

const DASHBOARD_DATA: ApproverDashboardData = {
  summary: { awaitingVerification: 4, overdueReviews: 1, closed: 26 },
  verificationQueue: [
    { id: 'CAR-2026-0021', issueTitle: 'Weld porosity', priority: 'High', status: 'Verification', dueDate: '2026-02-03' },
  ],
};

describe('ApproverDashboardComponent', () => {
  let fixture: ComponentFixture<ApproverDashboardComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ApproverDashboardComponent],
      providers: [
        provideRouter([]),
        { provide: ApproverDashboardService, useValue: { getDashboard: () => of(DASHBOARD_DATA) } },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(ApproverDashboardComponent);
    fixture.detectChanges();
  });

  it('renders summary and verification records from dashboard data', () => {
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('h1')?.textContent).toContain('Approver dashboard');
    expect(Array.from(element.querySelectorAll('.summary-card p'), (item) => item.textContent?.trim())).toEqual(['4', '1', '26']);
    expect(element.textContent).toContain('Weld porosity');
    expect(element.querySelector('.row-action')?.getAttribute('href')).toBe('/approver/cars/CAR-2026-0021/review');
  });

  it('opens and closes the profile dropdown', () => {
    fixture.componentInstance.toggleUserMenu();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.user-dropdown')).not.toBeNull();

    fixture.componentInstance.toggleUserMenu();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('.user-dropdown')).toBeNull();
  });

  it('shows a retryable error when the dashboard request fails', () => {
    const service = TestBed.inject(ApproverDashboardService);
    vi.spyOn(service, 'getDashboard').mockReturnValue(throwError(() => new Error('network error')));
    fixture.componentInstance.loadDashboard();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')?.textContent).toContain('could not be loaded');
  });

  it('explains when a 200 response could not be parsed as JSON', () => {
    const service = TestBed.inject(ApproverDashboardService);
    const parseError = new HttpErrorResponse({
      error: new SyntaxError('Unexpected token'),
      status: 200,
      statusText: 'OK',
    });
    vi.spyOn(service, 'getDashboard').mockReturnValue(throwError(() => parseError));
    fixture.componentInstance.loadDashboard();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('[role="alert"]')?.textContent).toContain('could not be parsed as JSON');
  });
});
