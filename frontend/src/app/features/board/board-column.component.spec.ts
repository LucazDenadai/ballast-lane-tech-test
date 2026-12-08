import { TestBed } from '@angular/core/testing';
import { Task } from './task.model';
import { BoardColumnComponent } from './board-column.component';

const task = (id: string): Task => ({
  id,
  title: `Task ${id}`,
  description: null,
  status: 'ToDo',
  dueDate: null,
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: '2026-12-01T10:00:00Z',
});

describe('BoardColumnComponent', () => {
  async function render(tasks: Task[]) {
    const fixture = TestBed.createComponent(BoardColumnComponent);
    fixture.componentRef.setInput('tasks', tasks);
    fixture.componentRef.setInput('today', '2026-12-08');
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('renders one card per task', async () => {
    const element = await render([task('a'), task('b')]);

    expect(element.querySelectorAll('app-task-card').length).toBe(2);
  });

  it('shows an empty state when there are no tasks', async () => {
    const element = await render([]);

    expect(element.textContent).toContain('No tasks here.');
  });
});
