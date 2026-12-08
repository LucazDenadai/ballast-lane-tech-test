import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Task } from './task.model';
import { TaskFormDialogComponent, TaskFormDialogData } from './task-form-dialog.component';

const existing: Task = {
  id: '1',
  title: 'Renew the TLS certificate',
  description: 'Overdue on purpose',
  status: 'InProgress',
  dueDate: '2026-12-06',
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: '2026-12-01T10:00:00Z',
};

describe('TaskFormDialogComponent', () => {
  const dialogRef = { close: vi.fn(), disableClose: false };
  const save = vi.fn();

  async function render(task: Task | null) {
    vi.clearAllMocks();
    dialogRef.disableClose = false;
    const data: TaskFormDialogData = { task, today: '2026-12-08', save };
    await TestBed.configureTestingModule({
      imports: [TaskFormDialogComponent],
      providers: [
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: MAT_DIALOG_DATA, useValue: data },
      ],
    }).compileComponents();
    const fixture = TestBed.createComponent(TaskFormDialogComponent);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const field = (name: string) =>
      element.querySelector<HTMLInputElement | HTMLTextAreaElement>(`[formControlName="${name}"]`)!;
    const type = (name: string, value: string) => {
      field(name).value = value;
      field(name).dispatchEvent(new Event('input'));
    };
    const submit = async () => {
      element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
      await fixture.whenStable();
    };
    const errorFor = (name: string) =>
      field(name).closest('mat-form-field')?.querySelector('mat-error')?.textContent;
    return { element, field, type, submit, errorFor };
  }

  it('creates: titled "New task", saves the trimmed values and closes as saved', async () => {
    const { element, type, submit } = await render(null);
    save.mockResolvedValue(undefined);
    type('title', '  Write tests  ');
    type('dueDate', '2026-12-10');

    await submit();

    expect(element.querySelector('h2')?.textContent).toContain('New task');
    expect(save).toHaveBeenCalledWith({
      title: 'Write tests',
      description: null,
      status: 'ToDo',
      dueDate: '2026-12-10',
    });
    expect(dialogRef.close).toHaveBeenCalledWith('saved');
  });

  it('shows field errors and does not save an empty title, a long description or a past due date', async () => {
    const { type, submit, errorFor } = await render(null);
    type('title', '   ');
    type('description', 'x'.repeat(2001));
    type('dueDate', '2026-12-07');

    await submit();

    expect(errorFor('title')).toContain('Enter a title, up to 200 characters.');
    expect(errorFor('description')).toContain('Use up to 2000 characters.');
    expect(errorFor('dueDate')).toContain('The due date cannot be earlier than today.');
    expect(save).not.toHaveBeenCalled();
  });

  it('edits: prefills the task and accepts its unchanged past due date', async () => {
    const { element, field, type, submit } = await render(existing);
    save.mockResolvedValue(undefined);
    expect(element.querySelector('h2')?.textContent).toContain('Edit task');
    expect(field('title').value).toBe('Renew the TLS certificate');
    type('title', 'Renew it');

    await submit();

    expect(save).toHaveBeenCalledWith({
      title: 'Renew it',
      description: 'Overdue on purpose',
      status: 'InProgress',
      dueDate: '2026-12-06',
    });
  });

  it('shows the API validation errors next to their fields and stays open', async () => {
    const { type, submit, errorFor } = await render(null);
    save.mockRejectedValue(
      new HttpErrorResponse({
        status: 400,
        error: { errors: { dueDate: ['The due date cannot be earlier than today.'] } },
      }),
    );
    type('title', 'Valid');

    await submit();

    expect(errorFor('dueDate')).toContain('The due date cannot be earlier than today.');
    expect(dialogRef.close).not.toHaveBeenCalled();
  });

  it('shows other API errors as a message', async () => {
    const { element, type, submit } = await render(null);
    save.mockRejectedValue(new HttpErrorResponse({ status: 0 }));
    type('title', 'Valid');

    await submit();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'The server cannot be reached.',
    );
  });

  it('cannot be closed while saving', async () => {
    const { element, type } = await render(null);
    let finish!: () => void;
    save.mockReturnValue(new Promise<void>((resolve) => (finish = resolve)));
    type('title', 'Valid');

    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await Promise.resolve();

    expect(dialogRef.disableClose).toBe(true);
    finish();
    await new Promise((resolve) => setTimeout(resolve));
    expect(dialogRef.disableClose).toBe(false);
  });

  it('closes as "gone" when the task no longer exists (404)', async () => {
    const { type, submit } = await render(existing);
    save.mockRejectedValue(new HttpErrorResponse({ status: 404 }));
    type('title', 'Renamed');

    await submit();

    expect(dialogRef.close).toHaveBeenCalledWith('gone');
  });

  it('marks the title as required and caps the due date year', async () => {
    const { field } = await render(null);

    expect(field('title').required).toBe(true);
    expect(field('dueDate').getAttribute('max')).toBe('9999-12-31');
  });
});
