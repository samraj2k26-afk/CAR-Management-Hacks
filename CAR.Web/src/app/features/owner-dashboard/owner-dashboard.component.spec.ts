import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { OwnerAssignedCar, OwnerDashboardComponent } from './owner-dashboard.component';

describe('OwnerDashboardComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OwnerDashboardComponent],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  it('should render the owner dashboard heading and summary counts', () => {
    const fixture = TestBed.createComponent(OwnerDashboardComponent);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('Owner dashboard');

    const summaryValues = Array.from(
      compiled.querySelectorAll('.summary-card p'),
      (element) => element.textContent?.trim(),
    );

    expect(summaryValues).toEqual(['6', '2', '1']);
  });

  it('should show an empty state when no assigned cars are available', () => {
    const fixture = TestBed.createComponent(OwnerDashboardComponent);
    fixture.componentInstance.cars.set([]);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('You do not have any assigned CARs yet.');
  });

  it('should show the pending Update CAR message when a row action is clicked', () => {
    const fixture = TestBed.createComponent(OwnerDashboardComponent);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const updateButton = compiled.querySelector('.row-action') as HTMLButtonElement;
    updateButton.click();
    fixture.detectChanges();

    expect(compiled.textContent).toContain('Update CAR for CAR-2026-0021 is placeholder-only');
  });

  it('should apply the 3-day due-soon window only to active assigned cars', () => {
    const fixture = TestBed.createComponent(OwnerDashboardComponent);
    const previewCars: OwnerAssignedCar[] = [
      {
        id: 'CAR-2026-1001',
        issueTitle: 'Active due soon',
        priority: 'High',
        status: 'Containment',
        dueDateIso: '2026-02-02T00:00:00Z',
      },
      {
        id: 'CAR-2026-1002',
        issueTitle: 'Active overdue',
        priority: 'Medium',
        status: 'Open',
        dueDateIso: '2026-01-29T00:00:00Z',
      },
      {
        id: 'CAR-2026-1003',
        issueTitle: 'Outside due-soon window',
        priority: 'Low',
        status: 'Verification',
        dueDateIso: '2026-02-05T00:00:00Z',
      },
      {
        id: 'CAR-2026-1004',
        issueTitle: 'Closed item excluded from due soon',
        priority: 'Critical',
        status: 'Closed',
        dueDateIso: '2026-02-01T00:00:00Z',
      },
      {
        id: 'CAR-2026-1005',
        issueTitle: 'Cancelled item excluded from overdue',
        priority: 'High',
        status: 'Cancelled',
        dueDateIso: '2026-01-28T00:00:00Z',
      },
    ];

    fixture.componentInstance.cars.set(previewCars);
    fixture.detectChanges();

    const summaryValues = fixture.componentInstance.summaryCards().map((card) => card.value);
    expect(summaryValues).toEqual([5, 1, 1]);
  });
});
