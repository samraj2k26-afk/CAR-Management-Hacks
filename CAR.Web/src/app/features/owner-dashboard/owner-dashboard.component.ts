import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

export type OwnerCarStatus =
  | 'Open'
  | 'Containment'
  | 'Root Cause Analysis'
  | 'Corrective Action'
  | 'Verification'
  | 'Closed'
  | 'Cancelled';

export type OwnerCarPriority = 'Critical' | 'High' | 'Medium' | 'Low';

export interface OwnerAssignedCar {
  id: string;
  issueTitle: string;
  priority: OwnerCarPriority;
  status: OwnerCarStatus;
  dueDateIso: string;
}

const PREVIEW_TODAY = new Date('2026-01-30T00:00:00Z');

const PLACEHOLDER_OWNER_CARS: OwnerAssignedCar[] = [
  {
    id: 'CAR-2026-0021',
    issueTitle: 'Weld porosity',
    priority: 'High',
    status: 'Containment',
    dueDateIso: '2026-02-02T00:00:00Z',
  },
  {
    id: 'CAR-2026-0019',
    issueTitle: 'Machined dimension out of spec',
    priority: 'Medium',
    status: 'Containment',
    dueDateIso: '2026-02-01T00:00:00Z',
  },
  {
    id: 'CAR-2026-0017',
    issueTitle: 'Surface scratch on housing',
    priority: 'Low',
    status: 'Root Cause Analysis',
    dueDateIso: '2026-01-28T00:00:00Z',
  },
  {
    id: 'CAR-2026-0014',
    issueTitle: 'Missing torque witness mark',
    priority: 'Critical',
    status: 'Corrective Action',
    dueDateIso: '2026-02-10T00:00:00Z',
  },
  {
    id: 'CAR-2026-0011',
    issueTitle: 'Paint blistering after cure cycle',
    priority: 'Medium',
    status: 'Closed',
    dueDateIso: '2026-02-05T00:00:00Z',
  },
  {
    id: 'CAR-2026-0008',
    issueTitle: 'Supplier certificate mismatch',
    priority: 'High',
    status: 'Cancelled',
    dueDateIso: '2026-02-12T00:00:00Z',
  },
];

@Component({
  imports: [RouterLink],
  selector: 'app-owner-dashboard',
  styleUrl: './owner-dashboard.component.css',
  templateUrl: './owner-dashboard.component.html',
})
export class OwnerDashboardComponent {
  public readonly cars = signal<OwnerAssignedCar[]>(PLACEHOLDER_OWNER_CARS);
  public readonly isLoading = signal(false);
  public readonly errorMessage = signal('');
  public readonly statusMessage = signal('');

  public readonly summaryCards = computed(() => {
    const cars = this.cars();

    return [
      { label: 'Assigned to me', value: cars.length },
      { label: 'Due soon', value: cars.filter((car) => this.isDueSoon(car)).length },
      { label: 'Overdue', value: cars.filter((car) => this.isOverdue(car)).length },
    ];
  });

  public readonly hasCars = computed(() => this.cars().length > 0);

  public onUpdateCar(car: OwnerAssignedCar): void {
    this.statusMessage.set(
      `Update CAR for ${car.id} is placeholder-only until the real owner update route is confirmed.`,
    );
  }

  public onUserMenu(): void {
    this.statusMessage.set('User menu actions are pending confirmation.');
  }

  public formatDate(dueDateIso: string): string {
    return new Intl.DateTimeFormat('en-US', {
      day: '2-digit',
      month: 'short',
      timeZone: 'UTC',
      year: 'numeric',
    }).format(new Date(dueDateIso));
  }

  public priorityClass(priority: OwnerCarPriority): string {
    return `priority-badge priority-${priority.toLowerCase()}`;
  }

  public statusClass(status: OwnerCarStatus): string {
    switch (status) {
      case 'Closed':
        return 'status-badge status-closed';
      case 'Cancelled':
        return 'status-badge status-cancelled';
      default:
        return 'status-badge status-active';
    }
  }

  private isDueSoon(car: OwnerAssignedCar): boolean {
    if (!this.isActiveStatus(car.status)) {
      return false;
    }

    const daysUntilDue = this.daysBetween(car.dueDateIso, PREVIEW_TODAY);
    return daysUntilDue >= 0 && daysUntilDue <= 3;
  }

  private isOverdue(car: OwnerAssignedCar): boolean {
    if (!this.isActiveStatus(car.status)) {
      return false;
    }

    return this.daysBetween(car.dueDateIso, PREVIEW_TODAY) < 0;
  }

  private isActiveStatus(status: OwnerCarStatus): boolean {
    return status !== 'Closed' && status !== 'Cancelled';
  }

  private daysBetween(dueDateIso: string, referenceDate: Date): number {
    const millisecondsPerDay = 24 * 60 * 60 * 1000;
    const dueDate = new Date(dueDateIso);
    return Math.floor((dueDate.getTime() - referenceDate.getTime()) / millisecondsPerDay);
  }
}
