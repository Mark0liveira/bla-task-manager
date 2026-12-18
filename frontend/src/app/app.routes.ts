import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { AccountPage } from './account-page';
import { TaskPage } from './task-page';
import { TaskApi } from './task-api';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  { path: 'login', component: AccountPage },
  { path: 'register', component: AccountPage, data: { register: true } },
  {
    path: 'tasks',
    component: TaskPage,
    canActivate: [async () => {
      const api = inject(TaskApi);
      const router = inject(Router);
      try {
        await api.me();
        return true;
      } catch {
        return router.createUrlTree(['/login']);
      }
    }],
  },
  { path: '**', redirectTo: 'login' },
];
