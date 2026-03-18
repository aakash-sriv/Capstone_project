import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth/auth';

@Component({
  selector: 'app-register',
  standalone: false,
  templateUrl: './register.html',
  styleUrl: './register.css',
})
export class Register {
  user = {
    username: '',
    password: ''
  };
  errorMessage = '';

  constructor(private auth: AuthService, private router: Router) {}

  register() {
    if (!this.user.username || !this.user.password) {
      this.errorMessage = 'Please fill out all fields.';
      return;
    }

    this.auth.register(this.user)
      .subscribe({
        next: () => {
          // Auto-login new user as normal User and go to dashboard
          this.auth.login(this.user).subscribe({
            next: (response) => {
              this.auth.saveSession(this.user.username, response);
              this.router.navigate(['/dashboard']);
            },
            error: () => {
              // Fallback: go to login if auto-login somehow fails
              this.router.navigate(['/login']);
            }
          });
        },
        error: (err) => {
          this.errorMessage = 'Registration failed. Try again.';
          console.error(err);
        }
      });
  }
}
