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

  /** Parses slot labels like "10:00–10:30 AM", "10:00-10:30 AM", "11:30 AM–12:00 PM", or legacy "10:00 AM". */
  private parseSlotStartLocalDate(slot: string): Date | null {
    const trimmed = slot.trim();
    const cross = trimmed.match(
      /^(\d{1,2}):(\d{2})\s*(AM|PM)\s*[-–—]\s*(\d{1,2}):(\d{2})\s*(AM|PM)$/i
    );
    if (cross) {
      let h = parseInt(cross[1], 10);
      const mi = parseInt(cross[2], 10);
      const ap = cross[3].toUpperCase();
      if (ap === 'PM' && h !== 12) h += 12;
      if (ap === 'AM' && h === 12) h = 0;
      const d = new Date();
      d.setHours(h, mi, 0, 0);
      return d;
    }
    const single = trimmed.match(/^(.+?)\s+(AM|PM)$/i);
    if (!single) return null;
    const ampm = single[2].toUpperCase();
    const timePart = single[1].trim();
    const startStr = timePart.split(/\s*[-–—]\s*/)[0].trim();
    const hm = startStr.match(/^(\d{1,2}):(\d{2})$/);
    if (!hm) return null;
    let hours = parseInt(hm[1], 10);
    const minutes = parseInt(hm[2], 10);
    if (ampm === 'PM' && hours !== 12) hours += 12;
    if (ampm === 'AM' && hours === 12) hours = 0;
    const appointmentDate = new Date();
    appointmentDate.setHours(hours, minutes, 0, 0);
    return appointmentDate;
  }

  confirmBooking() {
    if (!this.booking) return;
    this.loading = true;
    this.errorMessage = '';

    const appointmentDate = this.parseSlotStartLocalDate(this.booking.slot);
    if (!appointmentDate) {
      this.loading = false;
      this.errorMessage = 'Invalid time slot. Please go back and choose a slot again.';
      this.cdr.detectChanges();
      return;
    }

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
          if (err.status === 409) {
            this.errorMessage = 'This time slot was just booked by someone else. Please go back and choose a different slot.';
          } else {
            this.errorMessage = 'Failed to confirm booking. Please try again.';
          }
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
