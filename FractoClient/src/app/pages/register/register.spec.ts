import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { FormsModule } from '@angular/forms';
import { RouterTestingModule } from '@angular/router/testing';
import { Register } from './register';
import { AuthService } from '../../services/auth/auth';

describe('Register Component', () => {
  let component: Register;
  let fixture: ComponentFixture<Register>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HttpClientTestingModule, FormsModule, RouterTestingModule],
      declarations: [Register],
      providers: [AuthService],
    }).compileComponents();

    fixture = TestBed.createComponent(Register);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should initialize with empty fields', () => {
    expect(component.user.username).toBe('');
    expect(component.user.password).toBe('');
  });

  it('should set error when fields are empty on register', () => {
    component.user = { username: '', password: '' };
    component.register();
    expect(component.errorMessage).toBe('Please fill out all fields.');
  });

  it('should set error when username is empty', () => {
    component.user = { username: '', password: 'pass123' };
    component.register();
    expect(component.errorMessage).toBe('Please fill out all fields.');
  });

  it('should have no error initially', () => {
    expect(component.errorMessage).toBe('');
  });
});
