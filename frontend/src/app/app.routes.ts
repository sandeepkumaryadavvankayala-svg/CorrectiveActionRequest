import { Routes } from '@angular/router';
import { authenticatedGuard, guestOnlyGuard } from './core/auth/auth.guard';
import { DashboardPage } from './pages/dashboard/dashboard';
import { LoginPage } from './pages/login/login';
import { SignupPage } from './pages/signup/signup';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  { path: 'login', component: LoginPage, canActivate: [guestOnlyGuard] },
  { path: 'signup', component: SignupPage, canActivate: [guestOnlyGuard] },
  { path: 'dashboard', component: DashboardPage, canActivate: [authenticatedGuard] },
  { path: '**', redirectTo: 'dashboard' },
];
