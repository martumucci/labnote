import { Routes } from '@angular/router';
import { preferredTaskView } from './research-tasks.local-storage';
import { TaskListView } from './task-list/task-list-view';
import { Workspace } from './workspace/workspace';

// Both views are children of the workspace, so they share the store it provides.
export const researchTasksRoutes: Routes = [
  {
    path: '',
    component: Workspace,
    title: 'Research tasks · Labnote',
    children: [
      // Only an address that names no view falls back to the one the user last chose.
      { path: '', pathMatch: 'full', redirectTo: () => preferredTaskView() },
      { path: 'list', component: TaskListView },
      {
        path: 'board',
        loadComponent: () => import('./task-board/task-board-view').then((m) => m.TaskBoardView),
      },
    ],
  },
];
