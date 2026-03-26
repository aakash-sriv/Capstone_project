import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { AuthService } from './auth';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [AuthService],
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
    localStorage.clear();
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('should send login POST request', () => {
    const creds = { username: 'test', password: 'pass' };
    service.login(creds).subscribe((res) => {
      expect(res.token).toBe('jwt-token-123');
      expect(res.role).toBe('User');
    });

    const req = httpMock.expectOne('http://localhost:5207/api/user/login');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(creds);
    req.flush({ token: 'jwt-token-123', role: 'User', userId: 1 });
  });

  it('should send register POST request', () => {
    const userData = { username: 'newuser', password: 'pass123' };
    service.register(userData).subscribe((res) => {
      expect(res).toBeTruthy();
    });

    const req = httpMock.expectOne('http://localhost:5207/api/user/register');
    expect(req.request.method).toBe('POST');
    req.flush('User registered successfully');
  });

  it('should save session to localStorage', () => {
    const response = { token: 'abc123', role: 'Admin' as const, userId: 5 };
    service.saveSession('admin', response);

    expect(localStorage.getItem('token')).toBe('abc123');
    expect(localStorage.getItem('role')).toBe('Admin');
    expect(localStorage.getItem('userId')).toBe('5');
    expect(localStorage.getItem('username')).toBe('admin');
  });

  it('should clear session from localStorage', () => {
    localStorage.setItem('token', 'abc');
    localStorage.setItem('role', 'User');
    service.clearSession();

    expect(localStorage.getItem('token')).toBeNull();
    expect(localStorage.getItem('role')).toBeNull();
  });

  it('should return token from localStorage', () => {
    localStorage.setItem('token', 'my-token');
    expect(service.token).toBe('my-token');
  });

  it('should return isLoggedIn as true when token exists', () => {
    localStorage.setItem('token', 'some-token');
    expect(service.isLoggedIn).toBe(true);
  });

  it('should return isLoggedIn as false when no token', () => {
    expect(service.isLoggedIn).toBe(false);
  });

  it('should return isAdmin true for Admin role', () => {
    localStorage.setItem('role', 'Admin');
    expect(service.isAdmin).toBe(true);
  });

  it('should return isAdmin false for User role', () => {
    localStorage.setItem('role', 'User');
    expect(service.isAdmin).toBe(false);
  });
});
