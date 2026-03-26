import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { FormsModule } from '@angular/forms';
import { RouterTestingModule } from '@angular/router/testing';
import { Login } from './login';
import { AuthService } from '../../services/auth/auth';

describe('Login Component', () => {
  let component: Login;
  let fixture: ComponentFixture<Login>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HttpClientTestingModule, FormsModule, RouterTestingModule],
      declarations: [Login],
      providers: [AuthService],
    }).compileComponents();

    fixture = TestBed.createComponent(Login);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize with empty credentials', () => {
    expect(component.user.username).toBe('');
    expect(component.user.password).toBe('');
  });

  it('should set error message when fields are empty', () => {
    component.user = { username: '', password: '' };
    component.login();
    expect(component.errorMessage).toBe('Please enter both username and password.');
  });

  it('should set error message when only username is empty', () => {
    component.user = { username: '', password: 'pass' };
    component.login();
    expect(component.errorMessage).toBe('Please enter both username and password.');
  });

  it('should set error message when only password is empty', () => {
    component.user = { username: 'user', password: '' };
    component.login();
    expect(component.errorMessage).toBe('Please enter both username and password.');
  });

  it('should have no error message initially', () => {
    expect(component.errorMessage).toBe('');
  });
});
