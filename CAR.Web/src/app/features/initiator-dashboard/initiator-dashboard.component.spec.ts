import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { InitiatorDashboardComponent } from './initiator-dashboard.component';

describe('InitiatorDashboardComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [InitiatorDashboardComponent],
      providers: [provideRouter([])],
    }).compileComponents();
  });

  it('should render the dashboard heading and summary counts', () => {
    const fixture = TestBed.createComponent(InitiatorDashboardComponent);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('Initiator dashboard');

    const summaryValues = Array.from(
      compiled.querySelectorAll('.summary-card p'),
      (element) => element.textContent?.trim(),
    );

    expect(summaryValues).toEqual(['1', '3', '1']);
  });

  it('should show an empty state when no cars are available', () => {
    const fixture = TestBed.createComponent(InitiatorDashboardComponent);
    fixture.componentInstance.cars.set([]);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('You have not initiated any CARs yet.');
  });

  it('should show the pending Create CAR message when the primary button is clicked', () => {
    const fixture = TestBed.createComponent(InitiatorDashboardComponent);
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    const createButton = compiled.querySelector('.create-button') as HTMLButtonElement;
    createButton.click();
    fixture.detectChanges();

    expect(compiled.textContent).toContain('Create CAR route pending confirmation.');
  });
});
