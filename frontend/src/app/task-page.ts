import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { afterNextRender, Component, computed, ElementRef, inject, Injector, OnInit, signal, viewChild } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { displayError, TaskApi, TaskItem, TaskStatus } from './task-api';
import { ProductBrand } from './product-brand';
import { createTaskForm } from './task-form';

@Component({
  imports: [DatePipe, DecimalPipe, ReactiveFormsModule, ProductBrand],
  templateUrl: './task-page.html',
  styleUrl: './task-page.css',
})
export class TaskPage implements OnInit {
  private readonly api = inject(TaskApi);
  private readonly router = inject(Router);
  private readonly injector = inject(Injector);
  private readonly addButton = viewChild.required<ElementRef<HTMLButtonElement>>('addButton');
  private readonly titleInput = viewChild.required<ElementRef<HTMLInputElement>>('titleInput');
  readonly tasks = signal<TaskItem[]>([]);
  readonly loading = signal(true);
  readonly loadFailed = signal(false);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly formError = signal('');
  readonly notice = signal('');
  readonly editorOpen = signal(false);
  readonly editing = signal<TaskItem | null>(null);
  readonly statuses: Record<TaskStatus, string> = {
    Pending: 'Pending', InProgress: 'In progress', Completed: 'Completed',
  };
  readonly statusOrder: readonly TaskStatus[] = ['Pending', 'InProgress', 'Completed'];
  readonly statusIcons: Record<TaskStatus, string> = {
    Pending: 'icons/pending-dot.svg',
    InProgress: 'icons/in-progress-dot.svg',
    Completed: 'icons/completed-check.svg',
  };
  readonly counts = computed(() => {
    const counts: Record<TaskStatus, number> = { Pending: 0, InProgress: 0, Completed: 0 };
    for (const task of this.tasks()) {
      counts[task.status]++;
    }
    return counts;
  });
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

  add() {
    this.clear();
    this.openEditor();
  }

  edit(task: TaskItem) {
    this.editing.set(task);
    this.form.reset({
      title: task.title, description: task.description, status: task.status, due_date: task.due_date,
    });
    this.formError.set('');
    this.openEditor();
  }

  private openEditor() {
    this.editorOpen.set(true);
    afterNextRender(() => this.titleInput().nativeElement.focus(), { injector: this.injector });
  }

  cancel() {
    this.clear();
    this.restoreEditorFocus();
  }

  private restoreEditorFocus() {
    afterNextRender(() => {
      const addButton = this.addButton().nativeElement;
      if (addButton.getClientRects().length) {
        addButton.focus();
      } else {
        this.titleInput().nativeElement.focus();
      }
    }, { injector: this.injector });
  }

  private clear() {
    this.editorOpen.set(false);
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
      this.restoreEditorFocus();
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
      const removedEditedTask = this.editing()?.id === task.id;
      if (removedEditedTask) this.clear();
      this.notice.set('Task deleted.');
      await this.load();
      if (removedEditedTask) this.restoreEditorFocus();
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
