/** A task as the Tasks API returns it (TaskView). Dates are ISO strings; dueDate has no time (ADR-0001). */
export type TaskStatus = 'ToDo' | 'InProgress' | 'Done';

export interface Task {
  id: string;
  title: string;
  description: string | null;
  status: TaskStatus;
  dueDate: string | null;
  createdAt: string;
  updatedAt: string;
}

/** The editable fields, as PUT /tasks/{id} and POST /tasks expect them. */
export type TaskInput = Pick<Task, 'title' | 'description' | 'status' | 'dueDate'>;

export const STATUSES: readonly { status: TaskStatus; title: string }[] = [
  { status: 'ToDo', title: 'To do' },
  { status: 'InProgress', title: 'In progress' },
  { status: 'Done', title: 'Done' },
];

/** Due date first (earliest first, none last), then creation date (ADR-0001).
 * Due dates are yyyy-MM-dd, so they sort as text; timestamps are compared as instants. */
export function byBoardOrder(a: Task, b: Task): number {
  if (a.dueDate !== b.dueDate) {
    if (a.dueDate === null) return 1;
    if (b.dueDate === null) return -1;
    return a.dueDate < b.dueDate ? -1 : 1;
  }
  return Date.parse(a.createdAt) - Date.parse(b.createdAt);
}

/** "Due today" or "Due tomorrow" for an open task, else null (OPT-10). Dates are yyyy-MM-dd. */
export function dueLabel(task: Task, today: string): 'Due today' | 'Due tomorrow' | null {
  if (task.status === 'Done' || task.dueDate === null) {
    return null;
  }
  if (task.dueDate === today) {
    return 'Due today';
  }
  const tomorrow = new Date(`${today}T00:00:00Z`);
  tomorrow.setUTCDate(tomorrow.getUTCDate() + 1);
  return task.dueDate === tomorrow.toISOString().slice(0, 10) ? 'Due tomorrow' : null;
}

/** OPT-08: due before today and not done. `today` is the user's local date as yyyy-MM-dd. */
export function isOverdue(task: Task, today: string): boolean {
  return task.status !== 'Done' && task.dueDate !== null && task.dueDate < today;
}
