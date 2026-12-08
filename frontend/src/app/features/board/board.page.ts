import { LiveAnnouncer } from '@angular/cdk/a11y';
import { BreakpointObserver } from '@angular/cdk/layout';
import { ChangeDetectionStrategy, Component, inject, OnInit } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTabsModule } from '@angular/material/tabs';
import { map } from 'rxjs';
import { BoardColumnComponent } from './board-column.component';
import { STATUSES, Task, TaskStatus } from './task.model';
import { TasksStore } from './tasks.store';

/** ADR-0005: below 768px the board shows one column at a time, chosen with tabs. */
const NARROW = '(max-width: 767.98px)';

@Component({
  selector: 'app-board-page',
  imports: [BoardColumnComponent, MatButtonModule, MatProgressBarModule, MatTabsModule],
  providers: [TasksStore],
  templateUrl: './board.page.html',
  styleUrl: './board.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BoardPage implements OnInit {
  protected readonly store = inject(TasksStore);
  private readonly snackBar = inject(MatSnackBar);
  private readonly announcer = inject(LiveAnnouncer);

  protected readonly narrow = toSignal(
    inject(BreakpointObserver)
      .observe(NARROW)
      .pipe(map((state) => state.matches)),
    { initialValue: false },
  );
  /** Fixed while the page is open: overdue marks refresh on the next visit after midnight. */
  protected readonly today = localToday();

  ngOnInit(): void {
    void this.store.load();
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
