import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { Router } from '@angular/router';
import { HttpClient, HttpHeaders } from '@angular/common/http';

interface BookingState {
  doctor: { name: string; city: string; specialization: string; rating: number };
  slot: string;
  charge: number;
}

@Component({
  selector: 'app-confirm-booking',
  standalone: false,
  templateUrl: './confirm-booking.html',
  styleUrl: './confirm-booking.css',
})
export class ConfirmBooking implements OnInit {
  booking: BookingState | null = null;
  confirmed = false;
  bookingId = '';
  loading = false;
  errorMessage = '';

  // Today's date formatted nicely
  appointmentDate = '';

  constructor(
    private router: Router, 
    private http: HttpClient,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    const raw = sessionStorage.getItem('fracto_booking');
    if (raw) {
      this.booking = JSON.parse(raw) as BookingState;
      sessionStorage.removeItem('fracto_booking');
    } else {
      // No booking data — redirect back
      this.router.navigate(['/dashboard']);
      return;
    }

    // Format today's date e.g. "Tuesday, 18 March 2026"
    const today = new Date();
    this.appointmentDate = today.toLocaleDateString('en-IN', {
      weekday: 'long', day: 'numeric', month: 'long', year: 'numeric'
    });
  }

  confirmBooking() {
    if (!this.booking) return;
    this.loading = true;
    this.errorMessage = '';

    // Construct AppointmentDate
    const [time, ampm] = this.booking.slot.split(' ');
    let [hours, minutes] = time.split(':').map(Number);
    if (ampm === 'PM' && hours !== 12) hours += 12;
    if (ampm === 'AM' && hours === 12) hours = 0;

    const appointmentDate = new Date();
    appointmentDate.setHours(hours, minutes, 0, 0);

    const token = localStorage.getItem('token');
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);

    const body = {
      doctorId: (this.booking.doctor as any).doctorId,
      appointmentDate: appointmentDate
    };

    this.http.post<any>('http://localhost:5207/api/appointment', body, { headers })
      .subscribe({
        next: (res) => {
          this.bookingId = 'FRC-' + res.appointmentId + '-' + Math.random().toString(36).toUpperCase().slice(2, 5);
          this.confirmed = true;
          this.loading = false;
          this.cdr.detectChanges();
          
          // Auto redirect faster
          setTimeout(() => {
            if (this.confirmed) this.goToDashboard();
          }, 2000);
        },
        error: (err) => {
          this.loading = false;
          this.errorMessage = 'Failed to confirm booking. Please try again.';
          this.cdr.detectChanges();
          console.error(err);
        }
      });
  }

  goToDashboard() {
    this.router.navigate(['/dashboard'], { queryParams: { tab: 'appointments' } });
  }

  starsArray(rating: number): number[] {
    return Array.from({ length: 5 }, (_, i) => i < Math.round(rating) ? 1 : 0);
  }

  getAvatarColor(name: string): string {
    const colors = ['#4F46E5','#7C3AED','#EC4899','#0EA5E9','#10B981','#F59E0B','#EF4444','#06B6D4','#8B5CF6','#059669'];
    return colors[name.charCodeAt(0) % colors.length];
  }

  getInitials(name: string): string {
    return name.split(' ').map(w => w[0]).join('').toUpperCase().slice(0, 2);
  }
}
