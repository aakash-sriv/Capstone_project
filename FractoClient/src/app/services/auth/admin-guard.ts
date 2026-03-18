import { Injectable } from '@angular/core';
import { CanActivate, Router, UrlTree } from '@angular/router';
import { AuthService } from './auth';

@Injectable({
  providedIn: 'root',
})
export class AdminGuard implements CanActivate {
  constructor(private auth: AuthService, private router: Router) {}

  canActivate(): boolean | UrlTree {
    if (this.auth.isLoggedIn && this.auth.isAdmin) {
      return true;
    }
    // If logged in but not admin, send to main dashboard
    if (this.auth.isLoggedIn) {
      return this.router.parseUrl('/dashboard');
    }
    return this.router.parseUrl('/login');
  }
}

