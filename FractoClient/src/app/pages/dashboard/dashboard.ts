import { Component, OnInit, ChangeDetectorRef } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Router, ActivatedRoute } from '@angular/router';
import { NotificationService } from '../../services/notification.service';

interface Doctor {
  doctorId: number;
  name: string;
  city: string;
  rating: number;
  imageUrl?: string;
  specialization: string;
}

interface Specialization {
  specializationId: number;
  specializationName: string;
}

interface Appointment {
  appointmentId: number;
  doctorId: number;
  doctorName: string;
  specialization: string;
  city: string;
  appointmentDate: string;
  status: string;
}

@Component({
  selector: 'app-dashboard',
  standalone: false,
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
})
export class Dashboard implements OnInit {
  private readonly API = 'http://localhost:5207';

  // Role management
  userRole = '';
  username = '';


  // Tab navigation & Sidebar state
  isSidebarOpen: boolean = false;
  private _activeTab: 'overview' | 'appointments' | 'find' | 'admin' = 'overview';
  get activeTab() { return this._activeTab; }
  set activeTab(val: 'overview' | 'appointments' | 'find' | 'admin') {
    this._activeTab = val;
    if (val === 'appointments') {
      this.loadMyAppointments();
    }
    if (val === 'find' && !this.searched) {
      this.searchDoctors();
    }
    if (val === 'admin') {
      this.loadAllAppointmentsForAdmin();
    }
  }

  toggleSidebar() {
    this.isSidebarOpen = !this.isSidebarOpen;
  }

  closeSidebar() {
    if (this.isSidebarOpen) {
      this.isSidebarOpen = false;
    }
  }

  // Search & Filter state
  searchName   = '';
  filterCity   = '';
  filterSpecId: number | '' = '';
  filterRating: number | '' = '';

  // Data
  doctors:         Doctor[]         = [];   // all doctors (for overview)
  searchedDoctors: Doctor[]         = [];   // search results
  specializations: Specialization[] = [];
  appointments:    Appointment[]    = [];
  adminAppointments: any[]          = []; 
  overviewLoading = false;
  appointmentsLoading = false;
  adminAppointmentsLoading = false;
  loading = false;    // search loading
  searched = false;

  // Rating state
  ratingAppointmentId: number | null = null;
  ratingScore: number = 5;
  ratingComment: string = '';
  ratedDoctorIds = new Set<number>();
  doctorImageFailed = new Set<number>();

  // Add / Edit Doctor state (Admin)
  isDoctorModalOpen = false;
  editingDoctorId: number | null = null;
  addDoctorError = '';
  addDoctorLoading = false;
  newDoctor = {
    name: '',
    city: '',
    specialization: '',
    rating: 5.0,
    imageUrl: ''
  };

  constructor(
    private http: HttpClient, 
    private router: Router, 
    private route: ActivatedRoute,
    private cdr: ChangeDetectorRef,
    private notificationService: NotificationService
  ) {}

  ngOnInit() {
    const token = localStorage.getItem('token');
    if (!token) {
      this.router.navigate(['/login']);
      return;
    }

    this.userRole = localStorage.getItem('role') || 'User';
    this.username = localStorage.getItem('username') || (this.userRole === 'Admin' ? 'Admin' : 'Patient');
    
    this.loadSpecializations();
    this.loadAllDoctors();
    this.loadMyRatedDoctors();

    // Start SignalR
    this.notificationService.startConnection();
    this.notificationService.notifications$.subscribe(notif => {
      // More descriptive alert messages
      if (notif.type === 'NewBooking' && this.userRole === 'Admin') {
        alert(`New booking request: ${notif.message}`);
      } else if (notif.type === 'BookingApproved') {
        alert(`Appointment approved: ${notif.message}`);
      } else if (notif.type === 'BookingRejected') {
        alert(`Appointment rejected: ${notif.message}`);
      } else {
        alert(notif.message ?? 'You have a new notification.');
      }

      if (this.activeTab === 'appointments') this.loadMyAppointments();
      if (this.activeTab === 'admin') this.loadAllAppointmentsForAdmin();
    });

    // Check for tab query param
    this.route.queryParams.subscribe(params => {
      if (params['tab'] === 'appointments') {
        this.activeTab = 'appointments';
      }
    });
  }

  get avgRating(): string {
    if (!this.doctors.length) return '—';
    const avg = this.doctors.reduce((sum, d) => sum + d.rating, 0) / this.doctors.length;
    return avg.toFixed(1);
  }

  loadSpecializations() {
    this.http.get<Specialization[]>(`${this.API}/api/specialization`)
      .subscribe({ next: (data) => {
        this.specializations = data;
        // set default specialization for the form if it is empty
        if (this.specializations.length > 0 && !this.newDoctor.specialization) {
          this.newDoctor.specialization = this.specializations[0].specializationName;
        }
      }});
  }

  loadAllDoctors() {
    this.overviewLoading = true;
    this.http.get<Doctor[]>(`${this.API}/api/doctor`)
      .subscribe({
        next: (data) => {
          this.doctors = data;
          this.overviewLoading = false;
          this.cdr.detectChanges();
        },
        error: () => { this.overviewLoading = false; this.cdr.detectChanges(); }
      });
  }

  loadMyAppointments() {
    const token = localStorage.getItem('token');
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);
    
    this.appointmentsLoading = true;
    this.http.get<Appointment[]>(`${this.API}/api/appointment/my`, { headers })
      .subscribe({
        next: (data) => {
          this.appointments = data;
          this.loadMyRatedDoctors();
          this.appointmentsLoading = false;
          this.cdr.detectChanges();
        },
        error: () => { 
          this.appointmentsLoading = false; 
          this.cdr.detectChanges();
        }
      });
  }

  private loadMyRatedDoctors() {
    const token = localStorage.getItem('token');
    if (!token) return;
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);

    this.http.get<number[]>(`${this.API}/api/rating/my-doctors`, { headers })
      .subscribe({
        next: (ids) => this.ratedDoctorIds = new Set((ids ?? []).map(n => Number(n))),
        error: () => { /* keep old set */ }
      });
  }

  cancelAppointment(id: number) {
    if (!confirm('Are you sure you want to cancel this appointment?')) return;
    
    const token = localStorage.getItem('token');
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);
    
    this.http.delete(`${this.API}/api/appointment/cancel/${id}`, { headers })
      .subscribe({
        next: () => {
          if (this.activeTab === 'appointments') this.loadMyAppointments();
          if (this.activeTab === 'admin') this.loadAllAppointmentsForAdmin();
        },
        error: (err) => console.error(err)
      });
  }

  loadAllAppointmentsForAdmin() {
    const token = localStorage.getItem('token');
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);
    
    this.adminAppointmentsLoading = true;
    this.http.get<any[]>(`${this.API}/api/appointment/all`, { headers })
      .subscribe({
        next: (data) => {
          this.adminAppointments = data;
          this.adminAppointmentsLoading = false;
          this.cdr.detectChanges();
        },
        error: () => {
          this.adminAppointmentsLoading = false;
          this.cdr.detectChanges();
        }
      });
  }

  approveAppointment(id: number) {
    const token = localStorage.getItem('token');
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);
    
    this.http.post(`${this.API}/api/appointment/approve/${id}`, {}, { headers })
      .subscribe({
        next: () => this.loadAllAppointmentsForAdmin(),
        error: (err) => console.error(err)
      });
  }

  rejectAppointment(id: number) {
    if (!confirm('Are you sure you want to reject this appointment?')) return;
    
    const token = localStorage.getItem('token');
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);
    
    this.http.post(`${this.API}/api/appointment/reject/${id}`, {}, { headers })
      .subscribe({
        next: () => this.loadAllAppointmentsForAdmin(),
        error: (err) => console.error(err)
      });
  }

  deleteAppointment(id: number) {
    if (!confirm('Delete this appointment log permanently?')) return;

    const token = localStorage.getItem('token');
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);

    this.http.delete(`${this.API}/api/appointment/${id}`, { headers })
      .subscribe({
        next: () => this.loadAllAppointmentsForAdmin(),
        error: (err) => console.error(err)
      });
  }

  canRate(app: Appointment): boolean {
    const now = Date.now();
    const apptDate = new Date(app.appointmentDate).getTime();
    return app.status === 'Confirmed' && apptDate <= now && !this.ratedDoctorIds.has(Number(app.doctorId));
  }

  startRating(app: Appointment) {
    this.ratingAppointmentId = app.appointmentId;
    this.ratingScore = 5;
    this.ratingComment = '';
  }

  cancelRating() {
    this.ratingAppointmentId = null;
    this.ratingComment = '';
  }

  private ratingErrorMessage(err: unknown): string {
    const e = err as { error?: unknown; message?: string };
    const body = e.error;
    if (typeof body === 'string') return body;
    if (body && typeof body === 'object') {
      const o = body as Record<string, unknown>;
      if (typeof o['message'] === 'string' && o['message'] !== 'One or more validation errors occurred.') {
        return o['message'];
      }
      const errors = o['errors'];
      if (errors && typeof errors === 'object') {
        for (const key of Object.keys(errors as Record<string, unknown>)) {
          const arr = (errors as Record<string, unknown>)[key];
          if (Array.isArray(arr) && arr[0]) return String(arr[0]);
        }
      }
      if (typeof o['title'] === 'string') return o['title'];
    }
    return e.message || 'Could not submit rating.';
  }

  submitRating(app: Appointment) {
    if (!this.ratingAppointmentId || this.ratingAppointmentId !== app.appointmentId) return;

    const token = localStorage.getItem('token');
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);

    const body = {
      appointmentId: Number(app.appointmentId),
      score: Number(this.ratingScore),
      comment: this.ratingComment.trim() || null,
    };

    this.http.post(`${this.API}/api/rating`, body, { headers })
      .subscribe({
        next: () => {
          alert('Rating submitted. The doctor\'s average rating has been updated.');
          this.ratingAppointmentId = null;
          this.ratingComment = '';
          this.ratedDoctorIds.add(Number(app.doctorId));
          this.loadAllDoctors();      // refresh overview ratings
          this.loadMyAppointments();  // keep list up to date
        },
        error: (err) => {
          alert(this.ratingErrorMessage(err));
          console.error(err);
        }
      });
  }

  // --- ADMIN: ADD / EDIT / DELETE DOCTOR ---

  openAddDoctorModal() {
    this.addDoctorError = '';
    this.isDoctorModalOpen = true;
    this.editingDoctorId = null;
    this.newDoctor = { name: '', city: '', specialization: this.specializations.length ? this.specializations[0].specializationName : '', rating: 5.0, imageUrl: '' };
  }

  openEditDoctorModal(doc: Doctor, event: Event) {
    if (event) event.stopPropagation();
    this.addDoctorError = '';
    this.isDoctorModalOpen = true;
    this.editingDoctorId = doc.doctorId;
    this.newDoctor = {
      name: doc.name,
      city: doc.city,
      specialization: doc.specialization,
      rating: doc.rating,
      imageUrl: doc.imageUrl || ''
    };
  }

  closeDoctorModal() {
    this.isDoctorModalOpen = false;
    this.addDoctorError = '';
  }

  submitDoctor() {
    this.addDoctorError = '';

    if (!this.newDoctor.name || !this.newDoctor.city || !this.newDoctor.specialization) {
      this.addDoctorError = 'Please fill out name, city, and specialization.';
      return;
    }

    if (this.newDoctor.rating < 1 || this.newDoctor.rating > 5) {
      this.addDoctorError = 'Rating must be between 1 and 5.';
      return;
    }

    const token = localStorage.getItem('token');
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);

    const payload = {
      name: this.newDoctor.name,
      city: this.newDoctor.city,
      specialization: this.newDoctor.specialization,
      rating: Number(this.newDoctor.rating),
      imageUrl: this.newDoctor.imageUrl.trim() || null
    };

    this.addDoctorLoading = true;
    
    if (this.editingDoctorId) {
      this.http.put(`${this.API}/api/doctor/${this.editingDoctorId}`, payload, { headers })
        .subscribe({
          next: () => {
            this.addDoctorLoading = false;
            this.closeDoctorModal();
            this.loadAllDoctors(); // Refresh the list
            this.cdr.detectChanges(); // Force UI update
          },
          error: (err) => {
            this.addDoctorLoading = false;
            this.addDoctorError = this.ratingErrorMessage(err);
            this.cdr.detectChanges(); // Force UI update
            console.error(err);
          }
        });
    } else {
      this.http.post(`${this.API}/api/doctor`, payload, { headers })
        .subscribe({
          next: () => {
            this.addDoctorLoading = false;
            this.closeDoctorModal();
            this.loadAllDoctors(); // Refresh the list
            this.cdr.detectChanges(); // Force UI update
          },
          error: (err) => {
            this.addDoctorLoading = false;
            this.addDoctorError = this.ratingErrorMessage(err);
            this.cdr.detectChanges(); // Force UI update
            console.error(err);
          }
        });
    }
  }

  deleteDoctor(id: number, name: string, event?: Event) {
    if (event) event.stopPropagation();
    
    if (!confirm(`Are you sure you want to permanently delete Dr. ${name}? This will remove all their appointments and ratings.`)) {
      return;
    }

    const token = localStorage.getItem('token');
    const headers = new HttpHeaders().set('Authorization', `Bearer ${token}`);

    this.http.delete(`${this.API}/api/doctor/${id}`, { headers })
      .subscribe({
        next: () => {
          this.loadAllDoctors(); // Refresh the grid
          if (this.activeTab === 'appointments') this.loadMyAppointments();
          if (this.activeTab === 'admin') this.loadAllAppointmentsForAdmin();
        },
        error: (err) => {
          alert('Failed to delete doctor: ' + this.ratingErrorMessage(err));
          console.error(err);
        }
      });
  }

  searchDoctors() {
    this.loading = true;
    this.searched = true;

    const params: string[] = [];
    if (this.filterCity.trim())     params.push(`city=${encodeURIComponent(this.filterCity.trim())}`);
    if (this.filterSpecId !== '')   params.push(`specializationId=${this.filterSpecId}`);
    if (this.filterRating !== '')   params.push(`minRating=${this.filterRating}`);

    const query = params.length ? `?${params.join('&')}` : '';

    this.http.get<Doctor[]>(`${this.API}/api/doctor/search${query}`)
      .subscribe({
        next: (data) => {
          const name = this.searchName.toLowerCase().trim();
          this.searchedDoctors = name
            ? data.filter(d => d.name.toLowerCase().includes(name))
            : data;
          this.loading = false;
          this.cdr.detectChanges();
        },
        error: () => { 
          this.loading = false; 
          this.cdr.detectChanges();
        }
      });
  }

  clearFilters() {
    this.searchName   = '';
    this.filterCity   = '';
    this.filterSpecId = '';
    this.filterRating = '';
    this.searched = false;
    this.searchedDoctors = [];
  }

  starsArray(rating: number): number[] {
    return Array.from({ length: 5 }, (_, i) => i < Math.round(rating) ? 1 : 0);
  }

  navigateToDoctor(id: number) {
    this.router.navigate(['/doctor', id]);
  }

  getAvatarColor(name: string): string {
    const colors = ['#4F46E5','#7C3AED','#EC4899','#0EA5E9','#10B981','#F59E0B','#EF4444','#06B6D4','#8B5CF6','#059669'];
    return colors[name.charCodeAt(0) % colors.length];
  }

  onDoctorImageError(doc: Doctor) {
    this.doctorImageFailed.add(doc.doctorId);
    this.cdr.detectChanges();
  }

// Removed fallback photo logic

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

  logout(event?: Event) {
    event?.preventDefault();
    localStorage.removeItem('token');
    localStorage.removeItem('role');
    localStorage.removeItem('userId');
    localStorage.removeItem('username');
    this.notificationService.stopConnection();
    this.router.navigate(['/']);
  }
}
