import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { ApproverDashboardData, ApproverCarPriority, VerificationCar } from '../../models/approver-dashboard.model';
import { ApproverDashboardService } from '../../services/approver-dashboard.service';

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-approver-dashboard',
  styleUrl: './approver-dashboard.component.css',
  templateUrl: './approver-dashboard.component.html',
})
export class ApproverDashboardComponent implements OnInit {
  public readonly dashboard = signal<ApproverDashboardData | null>(null);
  public readonly isLoading = signal(true);
  public readonly errorMessage = signal('');
  public readonly isUserMenuOpen = signal(false);

  public constructor(private readonly dashboardService: ApproverDashboardService) {}

  public ngOnInit(): void {
    this.loadDashboard();
  }

  public loadDashboard(): void {
    this.isLoading.set(true);
    this.errorMessage.set('');

    this.dashboardService.getDashboard().subscribe({
      next: (data) => {
        this.dashboard.set(data);
        this.isLoading.set(false);
      },
      error: (error: unknown) => {
        this.dashboard.set(null);
        this.errorMessage.set(this.getErrorMessage(error));
        this.isLoading.set(false);
      },
    });
  }

  public toggleUserMenu(): void {
    this.isUserMenuOpen.update((isOpen) => !isOpen);
  }

  private getErrorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse && error.status === 200) {
      return 'The API returned HTTP 200, but its response could not be parsed as JSON. Check the Network response body and return the documented dashboard JSON contract.';
    }

    return 'Dashboard data could not be loaded. Please try again.';
  }

  public priorityClass(priority: ApproverCarPriority): string {
    return `priority-badge priority-${priority.toLowerCase()}`;
  }

  public formatDate(date: string): string {
    return new Intl.DateTimeFormat('en-US', {
      day: '2-digit',
      month: 'short',
      timeZone: 'UTC',
      year: 'numeric',
    }).format(new Date(`${date}T00:00:00Z`));
  }

  public trackCar(_index: number, car: VerificationCar): string {
    return car.id;
  }
}
