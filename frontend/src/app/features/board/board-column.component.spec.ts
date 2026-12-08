import { CdkDragDrop } from '@angular/cdk/drag-drop';
import { TestBed } from '@angular/core/testing';
import { Task } from './task.model';
import { BoardColumnComponent, TaskMove } from './board-column.component';
import { TaskStatus } from './task.model';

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
  async function renderFixture(tasks: Task[], dragDisabled = false) {
    const fixture = TestBed.createComponent(BoardColumnComponent);
    fixture.componentRef.setInput('status', 'Done');
    fixture.componentRef.setInput('tasks', tasks);
    fixture.componentRef.setInput('today', '2026-12-08');
    fixture.componentRef.setInput('dragDisabled', dragDisabled);
    await fixture.whenStable();
    return fixture;
  }
  const render = async (tasks: Task[]) => (await renderFixture(tasks)).nativeElement as HTMLElement;
  const drop = (fromStatus: TaskStatus, toStatus: TaskStatus, task: Task) =>
    ({
      item: { data: task },
      previousContainer: { data: fromStatus },
      container: { data: toStatus },
    }) as unknown as CdkDragDrop<TaskStatus, TaskStatus, Task>;

  it('renders one card per task', async () => {
    const element = await render([task('a'), task('b')]);

    expect(element.querySelectorAll('app-task-card').length).toBe(2);
  });

  it('shows an empty state when there are no tasks', async () => {
    const element = await render([]);

    expect(element.textContent).toContain('No tasks here.');
  });

  it('moves a card dropped in from another column to this column’s status (OPT-07)', async () => {
    const fixture = await renderFixture([]);
    const moves: TaskMove[] = [];
    fixture.componentInstance.move.subscribe((m) => moves.push(m));

    (fixture.componentInstance as unknown as { dropped: (e: unknown) => void }).dropped(
      drop('ToDo', 'Done', task('a')),
    );

    expect(moves).toEqual([{ task: task('a'), status: 'Done' }]);
  });

  it('ignores a drop inside the same column: the order is fixed by due date (ADR-0001)', async () => {
    const fixture = await renderFixture([task('a')]);
    const moves: TaskMove[] = [];
    fixture.componentInstance.move.subscribe((m) => moves.push(m));

    (fixture.componentInstance as unknown as { dropped: (e: unknown) => void }).dropped(
      drop('Done', 'Done', task('a')),
    );

    expect(moves).toEqual([]);
  });

  it('makes cards draggable unless dragging is disabled', async () => {
    const enabled = (await renderFixture([task('a')])).nativeElement as HTMLElement;
    expect(enabled.querySelector('.cdk-drag')).not.toBeNull();
    expect(enabled.querySelector('.cdk-drag-disabled')).toBeNull();

    const disabled = (await renderFixture([task('a')], true)).nativeElement as HTMLElement;
    expect(disabled.querySelector('.cdk-drag-disabled')).not.toBeNull();
  });
});
