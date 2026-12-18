import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export type TaskStatus = 'Pending' | 'InProgress' | 'Completed';

export interface TaskInput {
  title: string;
  description: string;
  status: TaskStatus;
  due_date: string;
}

export interface TaskItem extends TaskInput {
  id: string;
}

export interface Credentials {
  email: string;
  password: string;
}

@Injectable({ providedIn: 'root' })
export class TaskApi {
  private readonly http = inject(HttpClient);

  private csrf() {
    return firstValueFrom(this.http.get<void>('/api/auth/csrf'));
  }

  async register(credentials: Credentials) {
    await this.csrf();
    await firstValueFrom(this.http.post<void>('/api/auth/register', credentials));
  }

  async login(credentials: Credentials) {
    await this.csrf();
    await firstValueFrom(this.http.post<void>('/api/auth/login', credentials));
  }

  async logout() {
    await this.csrf();
    await firstValueFrom(this.http.post<void>('/api/auth/logout', {}));
  }

  me() {
    return firstValueFrom(this.http.get<{ id: string; email: string }>('/api/auth/me'));
  }

  list() {
    return firstValueFrom(this.http.get<TaskItem[]>('/api/tasks'));
  }

  async save(input: TaskInput, id?: string) {
    await this.csrf();
    if (id) {
      await firstValueFrom(this.http.put<void>('/api/tasks/' + id, input));
    } else {
      await firstValueFrom(this.http.post<TaskItem>('/api/tasks', input));
    }
  }

  async remove(id: string) {
    await this.csrf();
    await firstValueFrom(this.http.delete<void>('/api/tasks/' + id));
  }
}

export function displayError(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const details = error.error?.errors as Record<string, string[]> | undefined;
    if (details) {
      return Object.values(details).flat().join(' ');
    }

    if (error.status === 401) {
      return error.error?.title === 'Invalid email or password.'
        ? error.error.title
        : 'Your session expired. Sign in again.';
    }

    if (error.status >= 400 && error.status < 500 && error.error?.title) {
      return error.error.title;
    }
  }

  return 'We could not complete your request. Please try again.';
}
