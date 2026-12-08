import { CdkDrag, CdkDragDrop, CdkDropList } from '@angular/cdk/drag-drop';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { Task, TaskStatus } from './task.model';
import { TaskCardComponent } from './task-card.component';

export interface TaskMove {
  task: Task;
  status: TaskStatus;
}

/**
 * The cards of one status, already sorted by the store, or an empty state. Presentational.
 * A CDK drop list (OPT-07): a card dropped in from another column emits the same move as the status selector.
 */
@Component({
  selector: 'app-board-column',
  imports: [CdkDrag, CdkDropList, MatIconModule, TaskCardComponent],
  template: `
    <div
      class="list"
      cdkDropList
      [cdkDropListData]="status()"
      cdkDropListSortingDisabled
      (cdkDropListDropped)="dropped($event)"
    >
      @for (task of tasks(); track task.id) {
        <app-task-card
          cdkDrag
          [cdkDragData]="task"
          [cdkDragDisabled]="dragDisabled()"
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
    </div>
  `,
  styles: `
    .list {
      display: flex;
      flex-direction: column;
      gap: 12px;
      /* Fills the column (the page stretches it); an empty column is still a drop target. */
      flex: 1;
      min-height: 96px;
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
    .cdk-drop-list-receiving .empty,
    .cdk-drop-list-dragging .empty {
      border-color: var(--mat-sys-primary);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardColumnComponent {
  readonly status = input.required<TaskStatus>();
  readonly tasks = input.required<Task[]>();
  readonly today = input.required<string>();
  /** Tabs show one column at a time, so there is nowhere to drop; touch scrolling must win there. */
  readonly dragDisabled = input(false);
  readonly move = output<TaskMove>();
  readonly edit = output<Task>();
  readonly remove = output<Task>();

  protected dropped(event: CdkDragDrop<TaskStatus, TaskStatus, Task>): void {
    // The order inside a column is fixed by due date (ADR-0001), so only a change of column counts.
    if (event.previousContainer.data !== event.container.data) {
      this.move.emit({ task: event.item.data, status: event.container.data });
    }
  }
}
