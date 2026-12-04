import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

type CarStatus =
  | 'Draft'
  | 'Open'
  | 'Containment'
  | 'Root Cause Analysis'
  | 'Corrective Action'
  | 'Verification'
  | 'Closed'
  | 'Cancelled';

interface InitiatorCar {
  id: string;
  issueTitle: string;
  status: CarStatus;
}

const PLACEHOLDER_CARS: InitiatorCar[] = [
  { id: 'CAR-2026-0101', issueTitle: 'Weld porosity', status: 'Draft' },
  { id: 'CAR-2026-0104', issueTitle: 'Valve leak during pressure test', status: 'Open' },
  { id: 'CAR-2026-0112', issueTitle: 'Bracket misalignment on assembly jig', status: 'Containment' },
  { id: 'CAR-2026-0120', issueTitle: 'Incorrect torque record in build pack', status: 'Verification' },
  { id: 'CAR-2026-0084', issueTitle: 'Paint blistering after cure cycle', status: 'Closed' },
  { id: 'CAR-2026-0078', issueTitle: 'Missing lot traceability label', status: 'Cancelled' },
];

@Component({
  imports: [RouterLink],
  selector: 'app-initiator-dashboard',
  styleUrl: './initiator-dashboard.component.css',
  templateUrl: './initiator-dashboard.component.html',
})
export class InitiatorDashboardComponent {
  public readonly cars = signal<InitiatorCar[]>(PLACEHOLDER_CARS);
  public readonly isLoading = signal(false);
  public readonly errorMessage = signal('');
  public readonly statusMessage = signal('');
  public readonly createCarPendingMessage =
    'Create CAR route pending confirmation. I can wire the button as soon as you share the existing route.';

  public readonly summaryCards = computed(() => {
    const cars = this.cars();

    return [
      { label: 'My drafts', value: cars.filter((car) => car.status === 'Draft').length },
      {
        label: 'My open CARs',
        value: cars.filter(
          (car) => !['Draft', 'Closed', 'Cancelled'].includes(car.status),
        ).length,
      },
      { label: 'Closed', value: cars.filter((car) => car.status === 'Closed').length },
    ];
  });

  public readonly hasCars = computed(() => this.cars().length > 0);

  public onCreateCar(): void {
    this.statusMessage.set(this.createCarPendingMessage);
  }

  public onRowAction(car: InitiatorCar): void {
    this.statusMessage.set(
      `${this.getActionLabel(car.status)} for ${car.id} is placeholder-only until the destination route is confirmed.`,
    );
  }

  public onUserMenu(): void {
    this.statusMessage.set('User menu actions are pending confirmation.');
  }

  public getActionLabel(status: CarStatus): string {
    switch (status) {
      case 'Draft':
        return 'Open draft';
      case 'Closed':
      case 'Cancelled':
        return 'View CAR';
      default:
        return 'Track CAR';
    }
  }

  public statusClass(status: CarStatus): string {
    switch (status) {
      case 'Closed':
        return 'status-badge status-closed';
      case 'Cancelled':
        return 'status-badge status-cancelled';
      case 'Draft':
        return 'status-badge status-draft';
      default:
        return 'status-badge status-open';
    }
  }
}
