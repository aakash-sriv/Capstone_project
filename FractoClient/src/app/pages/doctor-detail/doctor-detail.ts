import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';

interface Doctor {
  doctorId: number;
  name: string;
  city: string;
  rating: number;
  specialization: string;
}

interface TimeSlot {
  label: string;      // e.g. "10:00 AM"
  value: string;      // e.g. "10:00"
  selected: boolean;
}

@Component({
  selector: 'app-doctor-detail',
  standalone: false,
  templateUrl: './doctor-detail.html',
  styleUrl: './doctor-detail.css',
})
export class DoctorDetail implements OnInit {
  private readonly API = 'http://localhost:5207';

  doctor: Doctor | null = null;
  loading = true;
  casesThisWeek = 0;
  selectedSlot: TimeSlot | null = null;
  slots: TimeSlot[] = [];

  // Stats shown on the card
  yearsExperience = 0;
  patientsSatisfied = 0;

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private http: HttpClient,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) { this.router.navigate(['/dashboard']); return; }

    this.http.get<Doctor>(`${this.API}/api/doctor/${id}`).subscribe({
      next: (doc) => {
        this.doctor = doc;
        this.loading = false;
        this.casesThisWeek = Math.floor(Math.random() * 18) + 5;
        this.yearsExperience = Math.floor(Math.random() * 15) + 4;
        this.patientsSatisfied = Math.floor(Math.random() * 200) + 800;
        this.buildSlots();
        this.cdr.detectChanges();
      },
      error: () => {
        this.loading = false;
        this.cdr.detectChanges();
        this.router.navigate(['/dashboard']);
      }
    });
  }

  buildSlots() {
    // 10:00 AM → 5:00 PM, every 30 minutes
    // Last slot starts at 4:30 PM (end 5:00 PM)
    const slots: TimeSlot[] = [];
    for (let h = 10; h < 17; h++) {
      for (let m = 0; m < 60; m += 30) {
        const hour12 = h > 12 ? h - 12 : h;
        const ampm   = h < 12 ? 'AM' : 'PM';
        const minStr = m === 0 ? '00' : '30';
        slots.push({
          label: `${hour12}:${minStr} ${ampm}`,
          value: `${String(h).padStart(2, '0')}:${minStr}`,
          selected: false,
        });
      }
    }
    this.slots = slots;
  }

  selectSlot(slot: TimeSlot) {
    this.slots.forEach(s => s.selected = false);
    slot.selected = true;
    this.selectedSlot = slot;
  }

  proceedToConfirm() {
    if (!this.selectedSlot || !this.doctor) return;
    sessionStorage.setItem('fracto_booking', JSON.stringify({
      doctor: this.doctor,
      slot: this.selectedSlot.label,
      charge: 250,
    }));
    this.router.navigate(['/confirm-booking']);
  }

  goBack() {
    this.router.navigate(['/dashboard']);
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

  getSpecBadgeClass(spec: string): string {
    const map: Record<string, string> = {
      'Cardiology':    'spec-red',
      'Neurology':     'spec-violet',
      'Pediatrics':    'spec-green',
      'Orthopedics':   'spec-blue',
      'Dermatology':   'spec-pink',
      'Gynecology':    'spec-fuchsia',
      'Oncology':      'spec-orange',
      'Psychiatry':    'spec-teal',
      'Ophthalmology': 'spec-sky',
    };
    return map[spec] ?? 'spec-indigo';
  }
}
