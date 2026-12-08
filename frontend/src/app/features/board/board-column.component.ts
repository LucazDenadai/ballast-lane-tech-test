import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { Task, TaskStatus } from './task.model';
import { TaskCardComponent } from './task-card.component';

export interface TaskMove {
  task: Task;
  status: TaskStatus;
}

/** The cards of one status, already sorted by the store, or an empty state. Presentational. */
@Component({
  selector: 'app-board-column',
  imports: [MatIconModule, TaskCardComponent],
  template: `
    @for (task of tasks(); track task.id) {
      <app-task-card
        [task]="task"
        [today]="today()"
        (statusChange)="move.emit({ task, status: $event })"
        (edit)="edit.emit(task)"
        (remove)="remove.emit(task)"
      />
    } @empty {
      <p class="empty">
        <mat-icon aria-hidden="true">inbox</mat-icon>
        No tasks here.
      </p>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 12px;
    }
    .empty {
      margin: 0;
      padding: 24px 8px;
      display: flex;
      flex-direction: column;
      align-items: center;
      gap: 4px;
      border: 1px dashed var(--mat-sys-outline-variant);
      border-radius: 12px;
      color: var(--mat-sys-on-surface-variant);
      font: var(--mat-sys-body-medium);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardColumnComponent {
  readonly tasks = input.required<Task[]>();
  readonly today = input.required<string>();
  readonly move = output<TaskMove>();
  readonly edit = output<Task>();
  readonly remove = output<Task>();
}
