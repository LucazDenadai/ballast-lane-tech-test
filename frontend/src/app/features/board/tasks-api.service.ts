import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { APP_CONFIG } from '../../core/api/app-config';
import { Task, TaskInput } from './task.model';

/** Typed calls to the Tasks API; the auth interceptor adds the token. Only TasksStore uses it (ADR-0005). */
@Injectable({ providedIn: 'root' })
export class TasksApiService {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(APP_CONFIG).tasksApiUrl}/tasks`;

  list(): Promise<Task[]> {
    return firstValueFrom(this.http.get<Task[]>(this.url));
  }

  create(input: TaskInput): Promise<Task> {
    return firstValueFrom(this.http.post<Task>(this.url, input));
  }

  /** 204 No Content: the empty body is dropped, so callers get undefined, not null. */
  async delete(id: string): Promise<void> {
    await firstValueFrom(this.http.delete(`${this.url}/${id}`));
  }

  update(id: string, input: TaskInput): Promise<Task> {
    return firstValueFrom(this.http.put<Task>(`${this.url}/${id}`, input));
  }
}
