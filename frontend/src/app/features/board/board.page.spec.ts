import { LiveAnnouncer } from '@angular/cdk/a11y';
import { BreakpointObserver } from '@angular/cdk/layout';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { of } from 'rxjs';
import { BoardPage } from './board.page';
import { STATUSES, Task } from './task.model';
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
  };
  const snackBar = { open: vi.fn() };
  const announcer = { announce: vi.fn() };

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

  it('shows a loading indicator while loading', async () => {
    const { fixture, element } = await render();
    store.loading.set(true);
    await fixture.whenStable();

    expect(element.querySelector('mat-progress-bar')).not.toBeNull();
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
});
