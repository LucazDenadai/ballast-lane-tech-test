import { LiveAnnouncer } from '@angular/cdk/a11y';
import { CdkDropListGroup } from '@angular/cdk/drag-drop';
import { BreakpointObserver } from '@angular/cdk/layout';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { of } from 'rxjs';
import { BoardColumnComponent } from './board-column.component';
import { BoardPage } from './board.page';
import { STATUSES, Task } from './task.model';
import {
  CONFIRM_DIALOG_MESSAGE_ID,
  ConfirmDialogComponent,
  ConfirmDialogData,
} from '../../shared/confirm-dialog.component';
import { TaskFormDialogComponent, TaskFormDialogData } from './task-form-dialog.component';
import { TasksStore } from './tasks.store';

const task: Task = {
  id: 'a',
  title: 'Task a',
  description: null,
  status: 'ToDo',
  dueDate: null,
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: '2026-12-01T10:00:00Z',
};

describe('BoardPage', () => {
  const store = {
    loading: signal(false),
    error: signal<string | null>(null),
    columns: signal(
      STATUSES.map(({ status, title }) => ({
        status,
        title,
        tasks: status === 'ToDo' ? [task] : [],
      })),
    ),
    load: vi.fn().mockResolvedValue(undefined),
    move: vi.fn(),
    create: vi.fn().mockResolvedValue(undefined),
    save: vi.fn().mockResolvedValue(undefined),
    delete: vi.fn(),
  };
  const snackBar = { open: vi.fn() };
  const announcer = { announce: vi.fn() };
  const dialog = { open: vi.fn() };

  async function render({ narrow = false } = {}) {
    vi.clearAllMocks();
    store.loading.set(false);
    store.error.set(null);
    TestBed.configureTestingModule({
      imports: [BoardPage],
      providers: [
        {
          provide: BreakpointObserver,
          useValue: { observe: () => of({ matches: narrow, breakpoints: {} }) },
        },
        { provide: MatSnackBar, useValue: snackBar },
        { provide: LiveAnnouncer, useValue: announcer },
        { provide: MatDialog, useValue: dialog },
      ],
    }).overrideComponent(BoardPage, {
      set: { providers: [{ provide: TasksStore, useValue: store }] },
    });
    const fixture = TestBed.createComponent(BoardPage);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  it('loads the tasks and shows three columns side by side on a wide screen', async () => {
    const { element } = await render();

    expect(store.load).toHaveBeenCalled();
    expect(
      Array.from(element.querySelectorAll('.column h2')).map((h) => h.textContent?.trim()),
    ).toEqual(['To do 1', 'In progress 0', 'Done 0']);
    expect(element.querySelector('mat-tab-group')).toBeNull();
  });

  it('shows one column at a time, with tabs, on a narrow screen', async () => {
    const { element } = await render({ narrow: true });

    expect(element.querySelector('mat-tab-group')).not.toBeNull();
    expect(element.querySelectorAll('[role="tab"]').length).toBe(3);
    expect(element.querySelector('mat-tab-group h2')?.textContent).toContain('To do');
  });

  it('shows card-shaped placeholders in each column while loading, and says so (OPT-12)', async () => {
    const { fixture, element } = await render();
    store.loading.set(true);
    await fixture.whenStable();

    expect(element.querySelector('[role="status"]')?.textContent).toContain('Loading tasks');
    expect(element.querySelectorAll('.skeleton-column')).toHaveLength(3);
    expect(element.querySelectorAll('.skeleton-card').length).toBeGreaterThanOrEqual(3);
    // The placeholders are decoration: screen readers hear only the status text.
    expect(element.querySelector('.skeleton')?.getAttribute('aria-hidden')).toBe('true');
  });

  it('keeps the status region in the page, so filling it is announced (OPT-12)', async () => {
    const { fixture, element } = await render();
    const status = element.querySelector('[role="status"]');
    expect(status).not.toBeNull();
    expect(status?.textContent?.trim()).toBe('');

    store.loading.set(true);
    await fixture.whenStable();

    expect(element.querySelector('[role="status"]')).toBe(status);
    expect(status?.textContent).toContain('Loading tasks');
  });

  it('shows one column of placeholders on a narrow screen (OPT-12)', async () => {
    const { fixture, element } = await render({ narrow: true });
    store.loading.set(true);
    await fixture.whenStable();

    expect(element.querySelectorAll('.skeleton-column')).toHaveLength(1);
    // Like the real tab view, without the framed column of the wide layout.
    expect(element.querySelector('.skeleton-column.column')).toBeNull();
  });

  it('shows a load error with a way to retry', async () => {
    const { fixture, element } = await render();
    store.error.set('The server cannot be reached. Please try again later.');
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')?.textContent).toContain(
      'The server cannot be reached.',
    );
    element.querySelector<HTMLButtonElement>('[role="alert"] button')!.click();
    expect(store.load).toHaveBeenCalledTimes(2);
  });

  it('announces where a moved card went, since its focused selector is re-created', async () => {
    const { fixture } = await render();
    store.move.mockResolvedValue(undefined);

    await (
      fixture.componentInstance as unknown as { move: (t: Task, s: string) => Promise<void> }
    ).move(task, 'Done');

    expect(announcer.announce).toHaveBeenCalledWith('Task a moved to Done.');
  });

  it('shows the error in a snackbar when a move fails', async () => {
    const { element, fixture } = await render();
    store.move.mockRejectedValue(new Error('Something went wrong. Please try again.'));

    (fixture.componentInstance as unknown as { move: (t: Task, s: string) => Promise<void> }).move(
      task,
      'Done',
    );
    await fixture.whenStable();
    await Promise.resolve();

    expect(store.move).toHaveBeenCalledWith(task, 'Done');
    expect(snackBar.open).toHaveBeenCalledWith('Something went wrong. Please try again.', 'Close', {
      duration: 5000,
    });
    expect(element).toBeTruthy();
  });

  it('opens the empty task dialog from "New task" and confirms a creation', async () => {
    const { element } = await render();
    dialog.open.mockReturnValue({ afterClosed: () => of('saved') });

    const newTask = element.querySelector<HTMLButtonElement>('button.new-task')!;
    expect(newTask.querySelector('mat-icon')?.getAttribute('aria-hidden')).toBe('true');
    newTask.click();

    expect(dialog.open).toHaveBeenCalledWith(TaskFormDialogComponent, expect.anything());
    const data = dialog.open.mock.calls[0][1].data as TaskFormDialogData;
    expect(data.task).toBeNull();
    await data.save({ title: 'T', description: null, status: 'ToDo', dueDate: null });
    expect(store.create).toHaveBeenCalled();
    expect(snackBar.open).toHaveBeenCalledWith('Task created.', 'Close', { duration: 3000 });
    expect(document.activeElement).toBe(newTask);
  });

  it('opens the dialog with the task when a card asks to edit it', async () => {
    const { element } = await render();
    dialog.open.mockReturnValue({ afterClosed: () => of(undefined) });

    element.querySelector<HTMLButtonElement>('button[aria-label="Edit Task a"]')!.click();

    const data = dialog.open.mock.calls[0][1].data as TaskFormDialogData;
    expect(data.task).toBe(task);
    await data.save({ title: 'T', description: null, status: 'Done', dueDate: null });
    expect(store.save).toHaveBeenCalledWith('a', {
      title: 'T',
      description: null,
      status: 'Done',
      dueDate: null,
    });
    expect(snackBar.open).not.toHaveBeenCalled();
  });

  it('says so when the edited task no longer exists', async () => {
    const { element } = await render();
    dialog.open.mockReturnValue({ afterClosed: () => of('gone') });

    element.querySelector<HTMLButtonElement>('button[aria-label="Edit Task a"]')!.click();

    expect(snackBar.open).toHaveBeenCalledWith('This task no longer exists.', 'Close', {
      duration: 5000,
    });
  });

  async function confirmDeleteOfTaskA(confirmed: boolean) {
    const rendered = await render();
    dialog.open.mockReturnValue({ afterClosed: () => of(confirmed) });
    rendered.element
      .querySelector<HTMLButtonElement>('button[aria-label="Delete Task a"]')!
      .click();
    await rendered.fixture.whenStable();
    await Promise.resolve();
    return rendered;
  }

  it('asks for confirmation in a dialog before deleting', async () => {
    store.delete.mockResolvedValue(undefined);

    await confirmDeleteOfTaskA(true);

    expect(dialog.open).toHaveBeenCalledWith(
      ConfirmDialogComponent,
      expect.objectContaining({ role: 'alertdialog', ariaDescribedBy: CONFIRM_DIALOG_MESSAGE_ID }),
    );
    const data = dialog.open.mock.calls[0][1].data as ConfirmDialogData;
    expect(data.message).toContain('Task a');
    expect(store.delete).toHaveBeenCalledWith('a');
    expect(snackBar.open).toHaveBeenCalledWith('Task deleted.', 'Close', { duration: 3000 });
  });

  it('changes nothing when the deletion is cancelled', async () => {
    await confirmDeleteOfTaskA(false);

    expect(store.delete).not.toHaveBeenCalled();
    expect(snackBar.open).not.toHaveBeenCalled();
  });

  it('shows the error when the deletion fails', async () => {
    store.delete.mockRejectedValue(new Error('Something went wrong. Please try again.'));

    await confirmDeleteOfTaskA(true);

    expect(snackBar.open).toHaveBeenCalledWith('Something went wrong. Please try again.', 'Close', {
      duration: 5000,
    });
  });

  it('lets cards be dragged between the side-by-side columns, but not in tab mode', async () => {
    const { fixture, element: wide } = await render();
    // The columns must share one drop list group, or cards cannot cross between them.
    expect(
      fixture.debugElement.query(By.directive(CdkDropListGroup))?.nativeElement.classList,
    ).toContain('columns');
    expect(wide.querySelector('.cdk-drag-disabled')).toBeNull();
    expect(wide.querySelector('.cdk-drag')).not.toBeNull();

    TestBed.resetTestingModule();
    const narrow = (await render({ narrow: true })).element;
    expect(narrow.querySelector('.cdk-drag-disabled')).not.toBeNull();
  });

  it('shows the error when the API rejects a dropped card, and the card stays where it was', async () => {
    store.move.mockRejectedValue(new Error('Something went wrong. Please try again.'));
    const { fixture } = await render();
    const done = fixture.debugElement
      .queryAll(By.directive(BoardColumnComponent))
      .find((column) => column.componentInstance.status() === 'Done')!;

    (done.componentInstance as unknown as { dropped: (e: unknown) => void }).dropped({
      item: { data: task },
      previousContainer: { data: 'ToDo' },
      container: { data: 'Done' },
    });
    await fixture.whenStable();

    expect(store.move).toHaveBeenCalledWith(task, 'Done');
    expect(snackBar.open).toHaveBeenCalledWith('Something went wrong. Please try again.', 'Close', {
      duration: 5000,
    });
  });
});
