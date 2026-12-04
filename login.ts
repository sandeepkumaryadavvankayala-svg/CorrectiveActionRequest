import { Component } from '@angular/core';
import {FormBuilder,FormGroup,Validators,ReactiveFormsModule, FormsModule } from '@angular/forms';
import { AuthService } from '../../app/services/auth';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.scss'
})
export class LoginComponent {

  email = '';
  password = '';
loginForm: FormGroup;
  constructor(private authService: AuthService,private fb: FormBuilder) {
    this.loginForm = this.fb.group({
      email: ['', [
        Validators.required,
        Validators.email
      ]],
      password: ['', [
        Validators.required,
        Validators.minLength(6)
      ]]
    });
  }

  login() {

    const payload = {
      email: this.email,
      password: this.password
    };
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }
console.log(this.loginForm.value);
    this.authService.login(payload).subscribe({
      next: (response) => {
        console.log('Login Success', response);

        localStorage.setItem(
          'token',
          response.token
        );
      },
      error: (error) => {
        console.error('Login Failed', error);
      }
    });
  }
}