import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';

interface Doctor {
  doctorId: number;
  name: string;
  city: string;
  rating: number;
  imageUrl?: string;
  specialization: string;
}

interface TimeSlot {
  label: string;      // e.g. "10:00–10:30 AM"
  value: string;      // e.g. "10:00" (slot start, 24h)
  selected: boolean;
  booked: boolean;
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

  // Avatar failure state
  doctorImageFailed = false;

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
        this.casesThisWeek = Math.floor(Math.random() * 18) + 5;
        this.yearsExperience = Math.floor(Math.random() * 15) + 4;
        this.patientsSatisfied = Math.floor(Math.random() * 200) + 800;
        this.buildSlots();
        this.fetchBookedSlots(doc.doctorId);
      },
      error: () => {
        this.loading = false;
        this.cdr.detectChanges();
        this.router.navigate(['/dashboard']);
      }
    });
  }

  private slotFace12h(h24: number, minutes: number): { face: string; ampm: 'AM' | 'PM' } {
    const ampm: 'AM' | 'PM' = h24 < 12 ? 'AM' : 'PM';
    let h12 = h24 % 12;
    if (h12 === 0) h12 = 12;
    const minStr = minutes === 0 ? '00' : '30';
    return { face: `${h12}:${minStr}`, ampm };
  }

  buildSlots() {
    // 10:00 AM → 5:00 PM, 30-minute windows (label shows start–end)
    const slots: TimeSlot[] = [];
    for (let h = 10; h <= 16; h++) {
      for (const m of [0, 30] as const) {
        let endH = h;
        let endM = m + 30;
        if (endM >= 60) {
          endH++;
          endM -= 60;
        }
        const start = this.slotFace12h(h, m);
        const end = this.slotFace12h(endH, endM);
        const label =
          start.ampm === end.ampm
            ? `${start.face}–${end.face} ${start.ampm}`
            : `${start.face} ${start.ampm}–${end.face} ${end.ampm}`;
        const minStr = m === 0 ? '00' : '30';
        slots.push({
          label,
          value: `${String(h).padStart(2, '0')}:${minStr}`,
          selected: false,
          booked: false,
        });
      }
    }
    this.slots = slots;
  }

  selectSlot(slot: TimeSlot) {
    if (slot.booked) return;
    this.slots.forEach(s => s.selected = false);
    slot.selected = true;
    this.selectedSlot = slot;
  }

  private fetchBookedSlots(doctorId: number) {
    const today = new Date().toISOString().split('T')[0];
    const token = localStorage.getItem('token');
    const headers: any = token ? { Authorization: `Bearer ${token}` } : {};

    this.http.get<string[]>(`${this.API}/api/appointment/booked-slots/${doctorId}?date=${today}`,
      { headers })
      .subscribe({
        next: (bookedDates) => {
          const bookedHours = new Set(
            bookedDates.map(d => {
              const dt = new Date(d);
              const h = String(dt.getHours()).padStart(2, '0');
              const m = dt.getMinutes() === 0 ? '00' : '30';
              return `${h}:${m}`;
            })
          );
          // Remove booked slots entirely
          this.slots = this.slots.filter(slot => !bookedHours.has(slot.value));
          this.loading = false;
          this.cdr.detectChanges();
        },
        error: () => {
          this.loading = false;
          this.cdr.detectChanges();
        }
      });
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

  onDoctorImageError() {
    this.doctorImageFailed = true;
    this.cdr.detectChanges();
  }

  getInitials(name: string): string {
    return name.split(' ').map(w => w[0]).join('').toUpperCase().slice(0, 2);
  }

  getSpecBadgeClass(spec: string): string {
    const map: Record<string, string> = {
      'Cardiology':    'bg-red-50 text-red-700',
      'Neurology':     'bg-violet-50 text-violet-700',
      'Pediatrics':    'bg-emerald-50 text-emerald-700',
      'Orthopedics':   'bg-blue-50 text-blue-700',
      'Dermatology':   'bg-pink-50 text-pink-700',
      'Gynecology':    'bg-fuchsia-50 text-fuchsia-700',
      'Oncology':      'bg-orange-50 text-orange-700',
      'Psychiatry':    'bg-teal-50 text-teal-700',
      'Ophthalmology': 'bg-sky-50 text-sky-700',
    };
    return map[spec] ?? 'bg-indigo-50 text-indigo-700';
  }
}
