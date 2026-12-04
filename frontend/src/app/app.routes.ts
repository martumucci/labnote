import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./core/layout/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'tasks' },
      {
        path: 'account',
        title: 'Account · Labnote',
        loadComponent: () => import('./features/account/account').then((m) => m.Account),
      },
      {
        path: 'tasks',
        loadChildren: () =>
          import('./features/research-tasks/research-tasks.routes').then(
            (m) => m.researchTasksRoutes,
          ),
      },
    ],
  },
  {
    path: '',
    loadChildren: () => import('./features/auth/auth.routes').then((m) => m.authRoutes),
  },
  { path: '**', redirectTo: '' },
];
