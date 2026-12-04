import { Routes } from '@angular/router';
import { CarReviewComponent } from './features/approver/pages/car-review/car-review.component';
import { ApproverDashboardComponent } from './features/approver/pages/approver-dashboard/approver-dashboard.component';
import { InitiatorDashboardComponent } from './features/initiator-dashboard/initiator-dashboard.component';
import { LoginComponent } from './features/login/login.component';
import { OwnerDashboardComponent } from './features/owner-dashboard/owner-dashboard.component';
import { Signup } from './signup/signup';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'sign-in',
  },
  {
    path: 'sign-in',
    component: LoginComponent,
  },
  {
    path: 'sign-up',
    component: Signup
  },
  {
    path: 'initiator-dashboard',
    component: InitiatorDashboardComponent,
  },
  {
    path: 'owner-dashboard',
    component: OwnerDashboardComponent,
  },
  {
    path: 'approver/dashboard',
    component: ApproverDashboardComponent,
  },
  {
    path: 'approver/cars/:id/review',
    component: CarReviewComponent,
  },
  {
    path: '**',
    redirectTo: 'sign-in',
  },
];
