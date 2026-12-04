import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: 'auth/signin', loadComponent: () => import('./signin/signin').then((module) => module.Signin) },
  { path: 'auth/signup', loadComponent: () => import('./signup/signup').then((module) => module.Signup) },
  { path: '', pathMatch: 'full', redirectTo: 'auth/signin' },
  { path: '**', redirectTo: 'auth/signin' },
];
