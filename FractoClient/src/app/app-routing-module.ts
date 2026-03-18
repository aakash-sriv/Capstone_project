import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';

import { Login } from './pages/login/login';
import { Register } from './pages/register/register';
import { Home } from './pages/home/home';
import { Dashboard } from './pages/dashboard/dashboard';
import { DoctorDetail } from './pages/doctor-detail/doctor-detail';
import { ConfirmBooking } from './pages/confirm-booking/confirm-booking';
import { AuthGuard } from './services/auth/auth-guard';
import { AdminGuard } from './services/auth/admin-guard';

const routes: Routes = [
  { path: '', component: Home, pathMatch: 'full' },
  { path: 'login', component: Login },
  { path: 'register', component: Register },

  // User dashboard (must be logged in, any role)
  { path: 'dashboard', component: Dashboard, canActivate: [AuthGuard] },

  // Admin route (same dashboard UI, but enforced admin role and admin tab)
  {
    path: 'admin',
    component: Dashboard,
    canActivate: [AdminGuard],
  },

  { path: 'doctor/:id', component: DoctorDetail, canActivate: [AuthGuard] },
  { path: 'confirm-booking', component: ConfirmBooking, canActivate: [AuthGuard] },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}
