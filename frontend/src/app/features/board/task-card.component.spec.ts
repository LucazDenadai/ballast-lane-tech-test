import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { TestBed } from '@angular/core/testing';
import { MatSelectHarness } from '@angular/material/select/testing';
import { Task } from './task.model';
import { TaskCardComponent } from './task-card.component';

const task: Task = {
  id: '1',
  title: 'Write the ADRs',
  description: 'All of them',
  status: 'ToDo',
  dueDate: '2026-12-07',
  createdAt: '2026-12-01T10:00:00Z',
  updatedAt: '2026-12-01T10:00:00Z',
};

describe('TaskCardComponent', () => {
  async function render(today: string) {
    const fixture = TestBed.createComponent(TaskCardComponent);
    fixture.componentRef.setInput('task', task);
    fixture.componentRef.setInput('today', today);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  it('shows the title, description and due date', async () => {
    const { element } = await render('2026-12-01');

    expect(element.textContent).toContain('Write the ADRs');
    expect(element.textContent).toContain('All of them');
    expect(element.textContent).toContain('Dec 7, 2026');
    expect(element.querySelector('.overdue')).toBeNull();
    expect(element.querySelector('mat-select')?.getAttribute('aria-label')).toBe(
      'Status of Write the ADRs',
    );
  });

  it('marks an overdue task (OPT-08)', async () => {
    const { element } = await render('2026-12-08');

    expect(element.querySelector('.overdue')?.textContent).toContain('Overdue');
  });

  it('emits edit from its labelled edit button', async () => {
    const { fixture, element } = await render('2026-12-01');
    let edited = false;
    fixture.componentInstance.edit.subscribe(() => (edited = true));

    const button = element.querySelector<HTMLButtonElement>(
      'button[aria-label="Edit Write the ADRs"]',
    )!;
    button.click();

    expect(edited).toBe(true);
  });

  it('emits remove from its labelled delete button', async () => {
    const { fixture, element } = await render('2026-12-01');
    let removed = false;
    fixture.componentInstance.remove.subscribe(() => (removed = true));

    element.querySelector<HTMLButtonElement>('button[aria-label="Delete Write the ADRs"]')!.click();

    expect(removed).toBe(true);
  });

  it('emits the new status chosen in the selector', async () => {
    const { fixture } = await render('2026-12-01');
    const emitted: string[] = [];
    fixture.componentInstance.statusChange.subscribe((status) => emitted.push(status));

    const select = await TestbedHarnessEnvironment.loader(fixture).getHarness(MatSelectHarness);
    await select.open();
    await select.clickOptions({ text: 'In progress' });

    expect(emitted).toEqual(['InProgress']);
  });

  it('reads "Due today" instead of the date when the task is due today (OPT-10)', async () => {
    const { element } = await render('2026-12-07');

    expect(element.querySelector('.due')?.textContent).toContain('Due today');
    expect(element.querySelector('.due')?.textContent).not.toContain('Dec 7, 2026');
    expect(element.querySelector('.due.soon')).not.toBeNull();
  });
});
