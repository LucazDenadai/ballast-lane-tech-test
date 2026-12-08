import { byBoardOrder, dueLabel, isOverdue, Task } from './task.model';

const task = (overrides: Partial<Task>): Task => ({
  id: 'id',
  title: 'Task',
  description: null,
  status: 'ToDo',
  dueDate: null,
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: '2026-12-01T10:00:00Z',
  ...overrides,
});

describe('task model', () => {
  it('orders a column by due date (earliest first, none last), then by creation date (ADR-0001)', () => {
    const tasks = [
      task({ id: 'no-date-new', createdAt: '2026-12-03T00:00:00Z' }),
      task({ id: 'late', dueDate: '2026-12-20' }),
      task({ id: 'no-date-old', createdAt: '2026-12-02T00:00:00Z' }),
      task({ id: 'soon', dueDate: '2026-12-09' }),
    ];

    expect([...tasks].sort(byBoardOrder).map((t) => t.id)).toEqual([
      'soon',
      'late',
      'no-date-old',
      'no-date-new',
    ]);
  });

  it('compares creation dates as instants, whatever their string format', () => {
    const tasks = [
      task({ id: 'later', createdAt: '2026-12-02T10:00:00.5+00:00' }),
      task({ id: 'earlier', createdAt: '2026-12-02T10:00:00Z' }),
    ];

    expect([...tasks].sort(byBoardOrder).map((t) => t.id)).toEqual(['earlier', 'later']);
  });

  it('marks a task overdue when it is due before today and not done (OPT-08)', () => {
    const today = '2026-12-08';

    expect(isOverdue(task({ dueDate: '2026-12-07' }), today)).toBe(true);
    expect(isOverdue(task({ dueDate: '2026-12-08' }), today)).toBe(false);
    expect(isOverdue(task({ dueDate: '2026-12-07', status: 'Done' }), today)).toBe(false);
    expect(isOverdue(task({ dueDate: null }), today)).toBe(false);
  });

  it('names a due date of today or tomorrow, across month and year ends (OPT-10)', () => {
    expect(dueLabel(task({ dueDate: '2026-12-08' }), '2026-12-08')).toBe('Due today');
    expect(dueLabel(task({ dueDate: '2026-12-09' }), '2026-12-08')).toBe('Due tomorrow');
    expect(dueLabel(task({ dueDate: '2027-01-01' }), '2026-12-31')).toBe('Due tomorrow');
    expect(dueLabel(task({ dueDate: '2026-03-01' }), '2026-02-28')).toBe('Due tomorrow');
    expect(dueLabel(task({ dueDate: '2026-12-10' }), '2026-12-08')).toBeNull();
    expect(dueLabel(task({ dueDate: '2026-12-07' }), '2026-12-08')).toBeNull();
    expect(dueLabel(task({ dueDate: '2026-12-08', status: 'Done' }), '2026-12-08')).toBeNull();
    expect(dueLabel(task({ dueDate: null }), '2026-12-08')).toBeNull();
  });
});
