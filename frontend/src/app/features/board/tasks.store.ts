import { HttpErrorResponse } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { toApiError } from '../../core/api/api-error';
import { byBoardOrder, STATUSES, Task, TaskInput, TaskStatus } from './task.model';
import { TasksApiService } from './tasks-api.service';

/** The board's state (ADR-0005): the only place that calls TasksApiService. Provided by BoardPage. */
@Injectable()
export class TasksStore {
  private readonly api = inject(TasksApiService);

  /**
   * Per task, the number of its latest change (move or edit). An older change's answer or rollback is ignored,
   * so it can never undo a newer one.
   */
  private readonly latestChange = new Map<string, number>();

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

  /**
   * Optimistic: the card moves at once; if the API refuses, its status goes back and the message is thrown.
   * The other fields come from the store's current copy, so a stale card never undoes a recent edit.
   */
  async move(task: Task, status: TaskStatus): Promise<void> {
    const current = this.tasks().find((t) => t.id === task.id);
    if (!current || current.status === status) {
      return;
    }
    const change = this.startChange(task.id);

    this.replace({ ...current, status });
    try {
      const { title, description, dueDate } = current;
      const saved = await this.api.update(task.id, { title, description, status, dueDate });
      if (this.isLatest(task.id, change)) {
        this.replace(saved);
      }
    } catch (error) {
      if (isNotFound(error)) {
        this.remove(task.id);
      } else if (this.isLatest(task.id, change)) {
        this.replace({ ...current });
      }
      throw new Error(toApiError(error).message, { cause: error });
    }
  }

  /** Errors reach the caller unchanged, so the form can show the API's field errors. */
  async create(input: TaskInput): Promise<void> {
    const created = await this.api.create(input);
    this.tasks.update((tasks) => [...tasks, created]);
  }

  /** Saves an edit; errors reach the caller unchanged, like create. */
  async save(id: string, input: TaskInput): Promise<void> {
    const change = this.startChange(id);
    try {
      const saved = await this.api.update(id, input);
      if (this.isLatest(id, change)) {
        this.replace(saved);
      }
    } catch (error) {
      if (isNotFound(error)) {
        this.remove(id);
      } else if (this.isLatest(id, change)) {
        // Nothing changed, so an earlier move of this task is the latest change again and may still roll back.
        this.latestChange.set(id, change - 1);
      }
      throw error;
    }
  }

  /**
   * Not optimistic: the card stays until the API confirms, so a failure leaves the board unchanged (#31).
   * A task already gone (404) counts as deleted.
   */
  async delete(id: string): Promise<void> {
    try {
      await this.api.delete(id);
    } catch (error) {
      if (!isNotFound(error)) {
        throw new Error(toApiError(error).message, { cause: error });
      }
    }
    this.remove(id);
  }

  private startChange(id: string): number {
    const change = (this.latestChange.get(id) ?? 0) + 1;
    this.latestChange.set(id, change);
    return change;
  }

  private isLatest(id: string, change: number): boolean {
    return this.latestChange.get(id) === change;
  }

  private replace(task: Task): void {
    this.tasks.update((tasks) => tasks.map((t) => (t.id === task.id ? task : t)));
  }

  private remove(id: string): void {
    this.tasks.update((tasks) => tasks.filter((t) => t.id !== id));
  }
}

/** The task is gone (deleted elsewhere): the board drops it instead of keeping a ghost card. */
function isNotFound(error: unknown): boolean {
  return error instanceof HttpErrorResponse && error.status === 404;
}
