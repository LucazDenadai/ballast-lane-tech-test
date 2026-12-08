import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { toApiError } from '../../core/api/api-error';
import { byBoardOrder, STATUSES, Task, TaskStatus } from './task.model';
import { TasksApiService } from './tasks-api.service';

/** The board's state (ADR-0005): the only place that calls TasksApiService. Provided by BoardPage. */
@Injectable()
export class TasksStore {
  private readonly api = inject(TasksApiService);

  readonly tasks = signal<Task[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly columns = computed(() =>
    STATUSES.map(({ status, title }) => ({
      status,
      title,
      tasks: this.tasks()
        .filter((task) => task.status === status)
        .sort(byBoardOrder),
    })),
  );

  async load(): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      this.tasks.set(await this.api.list());
    } catch (error) {
      this.error.set(toApiError(error).message);
    } finally {
      this.loading.set(false);
    }
  }

  /** Per task, the number of the latest move: an older move's answer or rollback must not undo a newer one. */
  private readonly latestMove = new Map<string, number>();

  /**
   * Optimistic: the card moves at once; if the API refuses, its status goes back and the message is thrown.
   * The other fields come from the store's current copy, so a stale card never undoes a recent edit.
   */
  async move(task: Task, status: TaskStatus): Promise<void> {
    const current = this.tasks().find((t) => t.id === task.id);
    if (!current || current.status === status) {
      return;
    }
    const move = (this.latestMove.get(task.id) ?? 0) + 1;
    this.latestMove.set(task.id, move);
    const isLatest = () => this.latestMove.get(task.id) === move;

    this.replace({ ...current, status });
    try {
      const { title, description, dueDate } = current;
      const saved = await this.api.update(task.id, { title, description, status, dueDate });
      if (isLatest()) {
        this.replace(saved);
      }
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 404) {
        this.tasks.update((tasks) => tasks.filter((t) => t.id !== task.id));
      } else if (isLatest()) {
        this.replace({ ...current });
      }
      throw new Error(toApiError(error).message, { cause: error });
    }
  }

  private replace(task: Task): void {
    this.tasks.update((tasks) => tasks.map((t) => (t.id === task.id ? task : t)));
  }
}
