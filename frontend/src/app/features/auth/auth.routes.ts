import { Routes } from '@angular/router';
import { AuthLayout } from './auth-layout';
import { Login } from './login/login';
import { Register } from './register/register';

export const authRoutes: Routes = [
  {
    path: '',
    component: AuthLayout,
    children: [
      { path: 'login', component: Login, title: 'Sign in · Labnote' },
      { path: 'register', component: Register, title: 'Create account · Labnote' },
    ],
  },
];
