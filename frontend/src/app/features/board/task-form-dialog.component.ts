import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, ElementRef, inject, signal } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { toApiError } from '../../core/api/api-error';
import { STATUSES, Task, TaskInput } from './task.model';

/** Same limits as the API's TaskItem (ADR-0001). */
const TITLE_MAX_LENGTH = 200;
const DESCRIPTION_MAX_LENGTH = 2000;

/** How the dialog ended: saved, or the task was deleted elsewhere (404). Undefined when cancelled. */
export type TaskFormResult = 'saved' | 'gone';

export interface TaskFormDialogData {
  /** Null to create a task. */
  task: Task | null;
  /** The user's local date as yyyy-MM-dd. */
  today: string;
  /** Saves through the page's store; rejects with the API error so the form can show it. */
  save: (input: TaskInput) => Promise<void>;
}

/** Create and edit a task (ADR-0005). */
@Component({
  selector: 'app-task-form-dialog',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  templateUrl: './task-form-dialog.component.html',
  styles: `
    form {
      display: contents;
    }
    mat-dialog-content {
      display: flex;
      flex-direction: column;
      gap: 4px;
    }
    .form-error {
      margin: 0 0 8px;
      color: var(--mat-sys-error);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskFormDialogComponent {
  protected readonly data = inject<TaskFormDialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef =
    inject<MatDialogRef<TaskFormDialogComponent, TaskFormResult>>(MatDialogRef);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  protected readonly statuses = STATUSES;
  protected readonly titleMaxLength = TITLE_MAX_LENGTH;
  protected readonly descriptionMaxLength = DESCRIPTION_MAX_LENGTH;

  protected readonly form = inject(NonNullableFormBuilder).group({
    title: [this.data.task?.title ?? '', validTitle],
    description: [this.data.task?.description ?? '', Validators.maxLength(DESCRIPTION_MAX_LENGTH)],
    status: [this.data.task?.status ?? STATUSES[0].status],
    dueDate: [
      this.data.task?.dueDate ?? '',
      notBefore(this.data.today, this.data.task?.dueDate ?? null),
    ],
  });
  protected readonly submitting = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }
    this.submitting.set(true);
    // A save in flight must finish in the open dialog, so its result or error is never lost.
    this.dialogRef.disableClose = true;
    this.error.set(null);
    const { title, description, status, dueDate } = this.form.getRawValue();
    try {
      await this.data.save({
        title: title.trim(),
        description: description.trim() ? description : null,
        status,
        dueDate: dueDate || null,
      });
      this.dialogRef.close('saved');
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 404) {
        this.dialogRef.close('gone');
        return;
      }
      this.showApiError(error);
    } finally {
      this.submitting.set(false);
      this.dialogRef.disableClose = false;
    }
  }

  private showApiError(error: unknown): void {
    const { message, fields } = toApiError(error);
    const controls = this.form.controls as Record<string, AbstractControl>;
    const shown = Object.entries(fields).filter(([field]) => field in controls);
    for (const [field, messages] of shown) {
      controls[field].setErrors({ server: messages.join(' ') });
      controls[field].markAsTouched();
    }
    if (shown.length === 0) {
      this.error.set(message);
    } else {
      this.focusFirstInvalid();
    }
  }

  // The form model, not the DOM's ng-invalid classes, which lag until the next change detection.
  private focusFirstInvalid(): void {
    const firstInvalid = Object.entries(this.form.controls).find(
      ([, control]) => control.invalid,
    )?.[0];
    this.host.nativeElement
      .querySelector<HTMLElement>(`[formControlName="${firstInvalid}"]`)
      ?.focus();
  }
}

function validTitle(control: AbstractControl<string>): ValidationErrors | null {
  const length = control.value.trim().length;
  return length > 0 && length <= TITLE_MAX_LENGTH ? null : { title: true };
}

/** ADR-0001: a due date set or changed cannot be before today; an unchanged past date does not block an edit. */
function notBefore(today: string, unchanged: string | null) {
  return (control: AbstractControl<string>): ValidationErrors | null =>
    control.value && control.value < today && control.value !== unchanged ? { past: true } : null;
}
