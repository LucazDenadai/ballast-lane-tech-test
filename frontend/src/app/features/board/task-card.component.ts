import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { dueLabel, isOverdue, STATUSES, Task, TaskStatus } from './task.model';

/** One task on the board. Presentational: the status selector only emits; the page decides (ADR-0005). */
@Component({
  selector: 'app-task-card',
  imports: [
    DatePipe,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatIconModule,
    MatSelectModule,
  ],
  template: `
    <mat-card appearance="outlined" class="card" [class.is-overdue]="overdue()">
      <mat-card-content>
        <div class="header">
          <h3 class="title">{{ task().title }}</h3>
          <span class="actions">
            <button
              mat-icon-button
              type="button"
              [attr.aria-label]="'Edit ' + task().title"
              (click)="edit.emit()"
            >
              <mat-icon aria-hidden="true">edit</mat-icon>
            </button>
            <button
              mat-icon-button
              type="button"
              [attr.aria-label]="'Delete ' + task().title"
              (click)="remove.emit()"
            >
              <mat-icon aria-hidden="true">delete</mat-icon>
            </button>
          </span>
        </div>
        @if (task().description) {
          <p class="description">{{ task().description }}</p>
        }
        @if (task().dueDate) {
          <p class="meta">
            <span class="due" [class.soon]="dueSoon()">
              <mat-icon aria-hidden="true">event</mat-icon>
              @if (dueSoon(); as label) {
                {{ label }}
              } @else {
                <span class="visually-hidden">Due</span>
                {{ task().dueDate | date: 'mediumDate' }}
              }
            </span>
            @if (overdue()) {
              <span class="overdue">Overdue</span>
            }
          </p>
        }
        <mat-form-field appearance="outline" subscriptSizing="dynamic" class="status">
          <mat-label>Status</mat-label>
          <mat-select
            [value]="task().status"
            [aria-label]="'Status of ' + task().title"
            (selectionChange)="statusChange.emit($event.value)"
          >
            @for (option of statuses; track option.status) {
              <mat-option [value]="option.status">{{ option.title }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    @use '@angular/material' as mat;

    .card {
      border-left: 4px solid var(--mat-sys-outline-variant);
    }
    .card.is-overdue {
      border-left-color: var(--mat-sys-error);
    }
    mat-card-content {
      display: flex;
      flex-direction: column;
      gap: 8px;
    }
    .header {
      display: flex;
      align-items: flex-start;
      justify-content: space-between;
      gap: 4px;
      margin: -8px -8px 0 0;
    }
    .actions {
      flex: none;
      display: flex;
    }
    .title {
      margin: 8px 0 0;
      font: var(--mat-sys-title-medium);
      overflow-wrap: anywhere;
    }
    .description {
      margin: 0;
      font: var(--mat-sys-body-medium);
      color: var(--mat-sys-on-surface-variant);
      display: -webkit-box;
      -webkit-line-clamp: 2;
      -webkit-box-orient: vertical;
      overflow: hidden;
      overflow-wrap: anywhere;
    }
    .meta {
      margin: 0;
      display: flex;
      align-items: center;
      gap: 8px;
      font: var(--mat-sys-label-large);
      color: var(--mat-sys-on-surface-variant);
    }
    .due {
      display: inline-flex;
      align-items: center;
      gap: 4px;
    }
    .due.soon {
      color: var(--mat-sys-primary);
      font-weight: 600;
    }
    .due mat-icon {
      font-size: 18px;
      width: 18px;
      height: 18px;
    }
    .overdue {
      padding: 2px 8px;
      border-radius: 8px;
      background: var(--mat-sys-error-container);
      color: var(--mat-sys-on-error-container);
      font: var(--mat-sys-label-medium);
    }
    .status {
      margin-top: 4px;
      @include mat.form-field-density(-4);
    }
    .visually-hidden {
      position: absolute;
      width: 1px;
      height: 1px;
      overflow: hidden;
      clip-path: inset(50%);
      white-space: nowrap;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskCardComponent {
  readonly task = input.required<Task>();
  /** The user's local date as yyyy-MM-dd. */
  readonly today = input.required<string>();
  readonly statusChange = output<TaskStatus>();
  readonly edit = output();
  readonly remove = output();

  protected readonly statuses = STATUSES;
  protected readonly overdue = computed(() => isOverdue(this.task(), this.today()));
  protected readonly dueSoon = computed(() => dueLabel(this.task(), this.today()));
}
