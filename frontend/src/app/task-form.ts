import { AbstractControl, NonNullableFormBuilder, Validators } from '@angular/forms';
import { TaskStatus } from './task-api';

export function trimmedLength(maximum: number) {
  return (control: AbstractControl<string>) => {
    const length = control.value.trim().length;
    return length >= 1 && length <= maximum ? null : { trimmedLength: true };
  };
}

export function createTaskForm(builder: NonNullableFormBuilder) {
  return builder.group({
    title: ['', trimmedLength(120)],
    description: ['', trimmedLength(2000)],
    status: builder.control<TaskStatus>('Pending'),
    due_date: ['', Validators.required],
  });
}
