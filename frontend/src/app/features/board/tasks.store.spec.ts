import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Task } from './task.model';
import { TasksApiService } from './tasks-api.service';
import { TasksStore } from './tasks.store';

const task = (id: string, status: Task['status'], dueDate: string | null = null): Task => ({
  id,
  title: `Task ${id}`,
  description: null,
  status,
  dueDate,
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: '2026-12-01T10:00:00Z',
});

describe('TasksStore', () => {
  const api = { list: vi.fn(), update: vi.fn(), create: vi.fn(), delete: vi.fn() };
  let store: TasksStore;

  beforeEach(() => {
    vi.clearAllMocks();
    TestBed.configureTestingModule({
      providers: [TasksStore, { provide: TasksApiService, useValue: api }],
    });
    store = TestBed.inject(TasksStore);
  });

  const columnIds = () => store.columns().map((column) => column.tasks.map((t) => t.id));

  it('loads tasks into three sorted columns, with a loading flag meanwhile', async () => {
    api.list.mockResolvedValue([
      task('b', 'ToDo'),
      task('a', 'ToDo', '2026-12-09'),
      task('c', 'Done'),
    ]);

    const load = store.load();
    expect(store.loading()).toBe(true);
    await load;

    expect(store.loading()).toBe(false);
    expect(store.columns().map((column) => column.title)).toEqual(['To do', 'In progress', 'Done']);
    expect(columnIds()).toEqual([['a', 'b'], [], ['c']]);
  });

  it('keeps the load error to show it', async () => {
    api.list.mockRejectedValue(new HttpErrorResponse({ status: 0 }));

    await store.load();

    expect(store.error()).toBe('The server cannot be reached. Please try again later.');
    expect(store.loading()).toBe(false);
  });

  it('moves a task at once and saves it through the API', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo', '2026-12-09')]);
    await store.load();
    let resolveSave!: (saved: Task) => void;
    api.update.mockReturnValue(new Promise((resolve) => (resolveSave = resolve)));

    const move = store.move(store.tasks()[0], 'InProgress');
    expect(columnIds()).toEqual([[], ['a'], []]);
    resolveSave(task('a', 'InProgress', '2026-12-09'));
    await move;

    expect(api.update).toHaveBeenCalledWith('a', {
      title: 'Task a',
      description: null,
      status: 'InProgress',
      dueDate: '2026-12-09',
    });
    expect(columnIds()).toEqual([[], ['a'], []]);
  });

  it('puts the task back and rejects with a message when the save fails', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();
    api.update.mockRejectedValue(new HttpErrorResponse({ status: 500 }));

    await expect(store.move(store.tasks()[0], 'Done')).rejects.toThrow(
      'Something went wrong. Please try again.',
    );

    expect(columnIds()).toEqual([['a'], [], []]);
  });

  it('does not call the API when the status does not change', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();

    await store.move(store.tasks()[0], 'ToDo');

    expect(api.update).not.toHaveBeenCalled();
  });

  it('keeps the latest move when an earlier move of the same task fails or answers late', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();
    let failFirst!: (error: unknown) => void;
    let answerSecond!: (saved: Task) => void;
    api.update
      .mockReturnValueOnce(new Promise((_, reject) => (failFirst = reject)))
      .mockReturnValueOnce(new Promise((resolve) => (answerSecond = resolve)));

    const first = store.move(store.tasks()[0], 'InProgress');
    const second = store.move(store.tasks()[0], 'Done');
    failFirst(new HttpErrorResponse({ status: 500 }));
    await expect(first).rejects.toThrow();
    expect(columnIds()).toEqual([[], [], ['a']]);
    answerSecond(task('a', 'Done'));
    await second;

    expect(columnIds()).toEqual([[], [], ['a']]);
  });

  it('removes a task the API no longer has (404) instead of putting it back', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();
    api.update.mockRejectedValue(
      new HttpErrorResponse({ status: 404, error: { detail: 'Task not found.' } }),
    );

    await expect(store.move(store.tasks()[0], 'Done')).rejects.toThrow('Task not found.');

    expect(store.tasks()).toEqual([]);
  });

  it('adds a created task to its column', async () => {
    api.list.mockResolvedValue([]);
    await store.load();
    const input = { title: 'New', description: null, status: 'InProgress' as const, dueDate: null };
    api.create.mockResolvedValue(task('n', 'InProgress'));

    await store.create(input);

    expect(api.create).toHaveBeenCalledWith(input);
    expect(columnIds()).toEqual([[], ['n'], []]);
  });

  it('replaces an edited task with the saved copy, moving it if its status changed', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();
    const input = { title: 'Renamed', description: 'More', status: 'Done' as const, dueDate: null };
    api.update.mockResolvedValue({ ...task('a', 'Done'), title: 'Renamed', description: 'More' });

    await store.save('a', input);

    expect(api.update).toHaveBeenCalledWith('a', input);
    expect(columnIds()).toEqual([[], [], ['a']]);
    expect(store.tasks()[0].title).toBe('Renamed');
  });

  it('lets create and save errors reach the caller unchanged, so forms can show field errors', async () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { title: ['Enter a title.'] } },
    });
    api.create.mockRejectedValue(error);
    api.update.mockRejectedValue(error);

    await expect(
      store.create({ title: '', description: null, status: 'ToDo', dueDate: null }),
    ).rejects.toBe(error);
    await expect(
      store.save('a', { title: '', description: null, status: 'ToDo', dueDate: null }),
    ).rejects.toBe(error);
  });

  it('rolls back a move that fails after an edit of the same task failed', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();
    let failMove!: (error: unknown) => void;
    api.update
      .mockReturnValueOnce(new Promise((_, reject) => (failMove = reject)))
      .mockRejectedValueOnce(new HttpErrorResponse({ status: 400 }));

    const move = store.move(store.tasks()[0], 'Done');
    await expect(
      store.save('a', { title: '', description: null, status: 'Done', dueDate: null }),
    ).rejects.toBeTruthy();
    failMove(new HttpErrorResponse({ status: 500 }));
    await expect(move).rejects.toThrow();

    expect(columnIds()).toEqual([['a'], [], []]);
  });

  it('ignores a late edit answer when a newer move of the task already happened', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();
    let answerSave!: (saved: Task) => void;
    api.update
      .mockReturnValueOnce(new Promise((resolve) => (answerSave = resolve)))
      .mockResolvedValueOnce(task('a', 'Done'));

    const save = store.save('a', {
      title: 'Task a',
      description: null,
      status: 'InProgress',
      dueDate: null,
    });
    await store.move(store.tasks()[0], 'Done');
    answerSave(task('a', 'InProgress'));
    await save;

    expect(columnIds()).toEqual([[], [], ['a']]);
  });

  it('removes a task the API no longer has (404) when saving it', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();
    api.update.mockRejectedValue(new HttpErrorResponse({ status: 404 }));

    await expect(
      store.save('a', { title: 'T', description: null, status: 'ToDo', dueDate: null }),
    ).rejects.toBeTruthy();

    expect(store.tasks()).toEqual([]);
  });

  it('removes a task once the API has deleted it', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo'), task('b', 'Done')]);
    await store.load();
    let confirmDelete!: () => void;
    api.delete.mockReturnValue(new Promise<void>((resolve) => (confirmDelete = resolve)));

    const removal = store.delete('a');
    expect(columnIds()).toEqual([['a'], [], ['b']]);
    confirmDelete();
    await removal;

    expect(api.delete).toHaveBeenCalledWith('a');
    expect(columnIds()).toEqual([[], [], ['b']]);
  });

  it('keeps the task and rejects with a message when the delete fails', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();
    api.delete.mockRejectedValue(new HttpErrorResponse({ status: 500 }));

    await expect(store.delete('a')).rejects.toThrow('Something went wrong. Please try again.');

    expect(columnIds()).toEqual([['a'], [], []]);
  });

  it('treats a task already gone (404) as deleted', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();
    api.delete.mockRejectedValue(new HttpErrorResponse({ status: 404 }));

    await store.delete('a');

    expect(store.tasks()).toEqual([]);
  });

  it('never brings a deleted task back when an earlier move answers late', async () => {
    api.list.mockResolvedValue([task('a', 'ToDo')]);
    await store.load();
    let answerMove!: (saved: Task) => void;
    api.update.mockReturnValue(new Promise((resolve) => (answerMove = resolve)));
    api.delete.mockResolvedValue(undefined);

    const move = store.move(store.tasks()[0], 'Done');
    await store.delete('a');
    answerMove(task('a', 'Done'));
    await move;

    expect(store.tasks()).toEqual([]);
  });
});
