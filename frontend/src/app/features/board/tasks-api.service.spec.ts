import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { APP_CONFIG } from '../../core/api/app-config';
import { TasksApiService } from './tasks-api.service';

describe('TasksApiService', () => {
  let api: TasksApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: APP_CONFIG,
          useValue: { usersApiUrl: 'http://users', tasksApiUrl: 'http://tasks' },
        },
      ],
    });
    api = TestBed.inject(TasksApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists the caller’s tasks', async () => {
    const list = api.list();
    http.expectOne({ method: 'GET', url: 'http://tasks/tasks' }).flush([{ id: '1' }]);

    await expect(list).resolves.toEqual([{ id: '1' }]);
  });

  it('replaces a task’s editable fields with PUT', async () => {
    const input = { title: 'T', description: null, status: 'Done' as const, dueDate: '2026-12-09' };

    const update = api.update('42', input);
    const request = http.expectOne({ method: 'PUT', url: 'http://tasks/tasks/42' });
    expect(request.request.body).toEqual(input);
    request.flush({ id: '42', ...input });

    await expect(update).resolves.toMatchObject({ id: '42', status: 'Done' });
  });
});
