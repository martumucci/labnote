import { Routes } from '@angular/router';
import { Login } from './login/login';
import { Register } from './register/register';

export const authRoutes: Routes = [
  { path: 'login', component: Login, title: 'Sign in · Labnote' },
  { path: 'register', component: Register, title: 'Create account · Labnote' },
];
