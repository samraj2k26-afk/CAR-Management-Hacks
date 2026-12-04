import { Routes } from '@angular/router';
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
    path: '**',
    redirectTo: 'sign-in',
  },
];
