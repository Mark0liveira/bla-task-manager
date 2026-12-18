import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, inject, OnInit, signal, viewChild } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { displayError, TaskApi, TaskItem, TaskStatus } from './task-api';
import { createTaskForm } from './task-form';

@Component({
  imports: [DatePipe, ReactiveFormsModule],
  templateUrl: './task-page.html',
})
export class TaskPage implements OnInit {
  private readonly api = inject(TaskApi);
  private readonly router = inject(Router);
  private readonly titleInput = viewChild.required<ElementRef<HTMLInputElement>>('titleInput');
  readonly tasks = signal<TaskItem[]>([]);
  readonly loading = signal(true);
  readonly loadFailed = signal(false);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly formError = signal('');
  readonly notice = signal('');
  readonly editing = signal<TaskItem | null>(null);
  readonly statuses: Record<TaskStatus, string> = {
    Pending: 'Pending', InProgress: 'In progress', Completed: 'Completed',
  };
  readonly form = createTaskForm(inject(NonNullableFormBuilder));

  ngOnInit() {
    void this.load();
  }

  async load() {
    this.loading.set(true);
    this.loadFailed.set(false);
    this.error.set('');
    try {
      this.tasks.set(await this.api.list());
    } catch (error) {
      this.loadFailed.set(true);
      await this.handleError(error);
    } finally {
      this.loading.set(false);
    }
  }

  edit(task: TaskItem) {
    this.editing.set(task);
    this.form.reset({
      title: task.title, description: task.description, status: task.status, due_date: task.due_date,
    });
    this.formError.set('');
    this.titleInput().nativeElement.focus();
  }

  clear() {
    this.editing.set(null);
    this.form.reset();
    this.formError.set('');
  }

  showError(field: 'title' | 'description' | 'due_date') {
    return this.form.controls[field].touched && this.form.controls[field].invalid;
  }

  async save() {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy()) return;

    const edited = this.editing();
    this.busy.set(true);
    this.formError.set('');
    this.notice.set('');
    try {
      await this.api.save(this.form.getRawValue(), edited?.id);
      this.clear();
      this.notice.set(edited ? 'Task updated.' : 'Task added.');
      await this.load();
    } catch (error) {
      await this.handleError(error, true);
    } finally {
      this.busy.set(false);
    }
  }

  async remove(task: TaskItem) {
    if (this.busy() || !window.confirm(`Delete “${task.title}”?`)) return;

    this.busy.set(true);
    this.error.set('');
    this.notice.set('');
    try {
      await this.api.remove(task.id);
      if (this.editing()?.id === task.id) this.clear();
      this.notice.set('Task deleted.');
      await this.load();
    } catch (error) {
      await this.handleError(error);
    } finally {
      this.busy.set(false);
    }
  }

  async logout() {
    if (this.busy()) return;
    this.busy.set(true);
    try {
      await this.api.logout();
      await this.router.navigate(['/login']);
    } catch (error) {
      await this.handleError(error);
    } finally {
      this.busy.set(false);
    }
  }

  private async handleError(error: unknown, fromForm = false) {
    if (error instanceof HttpErrorResponse && error.status === 401) {
      await this.router.navigate(['/login']);
      return;
    }

    (fromForm ? this.formError : this.error).set(displayError(error));
  }
}
