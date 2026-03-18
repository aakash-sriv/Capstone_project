import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth/auth';

@Component({
  selector: 'app-login',
  standalone: false,
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  user = {
    username: '',
    password: ''
  };
  errorMessage = '';

  constructor(private auth: AuthService, private router: Router) {}

  login() {
    if (!this.user.username || !this.user.password) {
      this.errorMessage = 'Please enter both username and password.';
      return;
    }

    this.auth.login(this.user)
      .subscribe({
        next: (response) => {
          this.auth.saveSession(this.user.username, response);

          // Redirect based on role
          if (response.role === 'Admin') {
            this.router.navigate(['/admin']);
          } else {
            this.router.navigate(['/dashboard']);
          }
        },
        error: (err) => {
          if (err.status === 401) {
            this.errorMessage = 'Invalid username or password.';
          } else {
            this.errorMessage = 'Server error. Please try again later.';
          }
          console.error(err);
        }
      });
  }
}
