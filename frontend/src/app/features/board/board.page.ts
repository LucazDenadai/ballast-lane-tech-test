import { LiveAnnouncer } from '@angular/cdk/a11y';
import { CdkDropListGroup } from '@angular/cdk/drag-drop';
import { BreakpointObserver } from '@angular/cdk/layout';
import {
  ChangeDetectionStrategy,
  computed,
  Component,
  ElementRef,
  inject,
  OnInit,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTabsModule } from '@angular/material/tabs';
import { firstValueFrom, map } from 'rxjs';
import {
  CONFIRM_DIALOG_MESSAGE_ID,
  ConfirmDialogComponent,
  ConfirmDialogData,
} from '../../shared/confirm-dialog.component';
import { BoardColumnComponent } from './board-column.component';
import { STATUSES, Task, TaskStatus } from './task.model';
import {
  TaskFormDialogComponent,
  TaskFormDialogData,
  TaskFormResult,
} from './task-form-dialog.component';
import { TasksStore } from './tasks.store';

/** ADR-0005: below 768px the board shows one column at a time, chosen with tabs. */
const NARROW = '(max-width: 767.98px)';

@Component({
  selector: 'app-board-page',
  imports: [BoardColumnComponent, CdkDropListGroup, MatButtonModule, MatIconModule, MatTabsModule],
  providers: [TasksStore],
  templateUrl: './board.page.html',
  styleUrl: './board.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardPage implements OnInit {
  protected readonly store = inject(TasksStore);
  private readonly snackBar = inject(MatSnackBar);
  private readonly announcer = inject(LiveAnnouncer);
  private readonly dialog = inject(MatDialog);
  private readonly newTaskButton = viewChild.required('newTask', {
    read: ElementRef<HTMLButtonElement>,
  });

  protected readonly narrow = toSignal(
    inject(BreakpointObserver)
      .observe(NARROW)
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );
  /** Placeholders while loading (OPT-12): one per column shown, so the layout does not jump. */
  protected readonly skeletonColumns = computed(() => (this.narrow() ? [0] : [0, 1, 2]));
  /** Fixed while the page is open: overdue marks refresh on the next visit after midnight. */
  protected readonly today = localToday();

  ngOnInit(): void {
    void this.store.load();
  }

  /** Null creates a task; the dialog saves through the store. */
  protected openTaskForm(task: Task | null): void {
    const data: TaskFormDialogData = {
      task,
      today: this.today,
      save: (input) => (task ? this.store.save(task.id, input) : this.store.create(input)),
    };
    this.dialog
      .open<TaskFormDialogComponent, TaskFormDialogData, TaskFormResult>(TaskFormDialogComponent, {
        data,
        width: '560px',
        maxWidth: '95vw',
      })
      .afterClosed()
      .subscribe((result) => {
        if (result === 'saved') {
          this.snackBar.open(task ? 'Task saved.' : 'Task created.', 'Close', { duration: 3000 });
          // The edited card may have moved to another column or tab, so focus a button that is still there.
          this.newTaskButton().nativeElement.focus();
        } else if (result === 'gone') {
          this.snackBar.open('This task no longer exists.', 'Close', { duration: 5000 });
        }
      });
  }

  /** Asks in a Material dialog first (#31); the card stays until the API confirms the deletion. */
  protected async confirmDelete(task: Task): Promise<void> {
    const confirmed = await firstValueFrom(
      this.dialog
        .open<ConfirmDialogComponent, ConfirmDialogData, boolean>(ConfirmDialogComponent, {
          data: {
            title: 'Delete task?',
            message: `"${task.title}" will be deleted. This cannot be undone.`,
            confirm: 'Delete',
          },
          // A destructive confirmation: announced as an alert, with the message as its description.
          role: 'alertdialog',
          ariaDescribedBy: CONFIRM_DIALOG_MESSAGE_ID,
          maxWidth: '95vw',
        })
        .afterClosed(),
    );
    if (!confirmed) {
      return;
    }
    try {
      await this.store.delete(task.id);
      this.snackBar.open('Task deleted.', 'Close', { duration: 3000 });
      // The card and its delete button are gone, so focus a button that is still there.
      this.newTaskButton().nativeElement.focus();
    } catch (error) {
      // TasksStore rethrows every failure as an Error carrying the user-facing message, as for move.
      this.snackBar.open((error as Error).message, 'Close', { duration: 5000 });
    }
  }

  protected async move(task: Task, status: TaskStatus): Promise<void> {
    try {
      await this.store.move(task, status);
      // The moved card and its focused selector are re-created elsewhere, so say where it went.
      const column = STATUSES.find((s) => s.status === status)?.title;
      void this.announcer.announce(`${task.title} moved to ${column}.`);
    } catch (error) {
      this.snackBar.open((error as Error).message, 'Close', { duration: 5000 });
    }
  }
}

/** The user's local date as yyyy-MM-dd, the format of due dates. */
function localToday(): string {
  const now = new Date();
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}
