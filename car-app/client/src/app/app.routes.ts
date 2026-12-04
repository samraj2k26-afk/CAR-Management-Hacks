import { Routes } from '@angular/router';
import { authGuard } from './api';
import { Login } from './login';
import { DashboardPage } from './dashboard';
import { CarList } from './car-list';
import { CarNew } from './car-new';
import { CarDetailPage } from './car-detail';

export const routes: Routes = [
  { path: 'login', component: Login, title: 'Sign in – CAR' },
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  { path: 'dashboard', component: DashboardPage, canActivate: [authGuard], title: 'Dashboard – CAR' },
  { path: 'cars', component: CarList, canActivate: [authGuard], title: 'CARs – CAR' },
  { path: 'cars/new', component: CarNew, canActivate: [authGuard], title: 'Raise a CAR' },
  { path: 'cars/:id', component: CarDetailPage, canActivate: [authGuard], title: 'CAR detail' },
  { path: '**', redirectTo: 'dashboard' }
];
