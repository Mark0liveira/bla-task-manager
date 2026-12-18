import { FormBuilder } from '@angular/forms';
import { describe, expect, it } from 'vitest';
import { createTaskForm } from './task-form';

describe('task form', () => {
  it('requires a title, description and due date', () => {
    const form = createTaskForm(new FormBuilder().nonNullable);
    form.patchValue({ title: '   ', description: '\t' });

    expect(form.controls.title.invalid).toBe(true);
    expect(form.controls.description.invalid).toBe(true);
    expect(form.controls.due_date.invalid).toBe(true);
  });

  it('checks field limits after trimming and defaults to Pending', () => {
    const form = createTaskForm(new FormBuilder().nonNullable);
    form.patchValue({
      title: ' ' + 'x'.repeat(120) + ' ',
      description: 'y'.repeat(2000),
      due_date: '2020-01-01',
    });

    expect(form.valid).toBe(true);
    expect(form.value.status).toBe('Pending');

    form.controls.description.setValue('y'.repeat(2001));
    expect(form.invalid).toBe(true);
  });
});
