import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { TaskApi, TaskItem } from './task-api';
import { TaskPage } from './task-page';

const tasks: TaskItem[] = [
  { id: '1', title: 'Plan work', description: 'Write notes', due_date: '2027-01-15', status: 'Pending' },
  { id: '2', title: 'Review work', description: 'Read notes', due_date: '2027-01-16', status: 'Completed' },
];

async function renderTasks(save = vi.fn<TaskApi['save']>()) {
  const list = vi.fn().mockResolvedValue(tasks);
  TestBed.configureTestingModule({
    imports: [TaskPage],
    providers: [provideRouter([]), { provide: TaskApi, useValue: { list, save } }],
  });
  const fixture = TestBed.createComponent(TaskPage);
  await fixture.whenStable();
  return fixture;
}

describe('task dashboard', () => {
  it('shows the totals from the loaded tasks for each status', async () => {
    const fixture = await renderTasks();
    const totals = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll<HTMLDListElement>('.task-totals > div'),
    ).map((group) => [group.querySelector('dt')?.textContent?.trim(), group.querySelector('dd')?.textContent?.trim()]);

    expect(totals).toEqual([['Pending', '01'], ['In progress', '00'], ['Completed', '01']]);
  });

  it('opens the editor from the mobile add button and clears it after cancelling', async () => {
    const fixture = await renderTasks();
    const root = fixture.nativeElement as HTMLElement;
    const add = root.querySelector<HTMLButtonElement>('.mobile-add')!;
    const editor = root.querySelector<HTMLElement>('#task-editor')!;

    expect(add.getAttribute('aria-expanded')).toBe('false');
    add.click();
    await fixture.whenStable();

    expect(add.getAttribute('aria-expanded')).toBe('true');
    expect(editor.classList.contains('editor-open')).toBe(true);

    root.querySelector<HTMLButtonElement>('.mobile-close')!.click();
    await fixture.whenStable();

    expect(add.getAttribute('aria-expanded')).toBe('false');
    expect(fixture.componentInstance.form.controls.title.value).toBe('');
  });

  it('shows a save error and lets the user retry with the same form values', async () => {
    const errorMessage = 'The task could not be saved.';
    const save = vi.fn<TaskApi['save']>()
      .mockRejectedValueOnce(new HttpErrorResponse({ status: 400, error: { title: errorMessage } }))
      .mockResolvedValueOnce(undefined);
    const fixture = await renderTasks(save);
    const root = fixture.nativeElement as HTMLElement;
    const submit = root.querySelector<HTMLButtonElement>('#task-editor button[type="submit"]')!;
    const newTask = {
      title: 'Prepare the demo',
      description: 'Review the task flow',
      status: 'Pending' as const,
      due_date: '2027-01-20',
    };
    const form = fixture.componentInstance.form;
    form.setValue(newTask);
    await fixture.whenStable();

    submit.click();
    await fixture.whenStable();

    expect(root.querySelector('#task-editor [role="alert"]')?.textContent?.trim()).toBe(errorMessage);
    expect(form.getRawValue()).toEqual(newTask);
    expect(submit.disabled).toBe(false);

    submit.click();
    await fixture.whenStable();

    expect(save.mock.calls).toEqual([[newTask, undefined], [newTask, undefined]]);
    expect(root.querySelector('#task-editor [role="alert"]')).toBeNull();
    expect(root.querySelector('.notice')?.textContent?.trim()).toBe('Task added.');
  });
});
