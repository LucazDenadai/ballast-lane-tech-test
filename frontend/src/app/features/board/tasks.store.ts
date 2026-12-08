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

  /** Optimistic: the card moves at once; if the API refuses, it goes back and the message is thrown. */
  async move(task: Task, status: TaskStatus): Promise<void> {
    this.replace({ ...task, status });
    try {
      const { title, description, dueDate } = task;
      this.replace(await this.api.update(task.id, { title, description, status, dueDate }));
    } catch (error) {
      this.replace(task);
      throw new Error(toApiError(error).message, { cause: error });
    }
  }

  private replace(task: Task): void {
    this.tasks.update((tasks) => tasks.map((t) => (t.id === task.id ? task : t)));
  }
}
