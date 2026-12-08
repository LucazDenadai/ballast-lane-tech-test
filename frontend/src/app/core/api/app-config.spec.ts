import { loadAppConfig } from './app-config';

describe('loadAppConfig', () => {
  it('returns the API base URLs from config.json', async () => {
    const config = { usersApiUrl: 'http://users', tasksApiUrl: 'http://tasks' };
    const fetchConfig = vi.fn().mockResolvedValue(new Response(JSON.stringify(config)));

    await expect(loadAppConfig(fetchConfig)).resolves.toEqual(config);
    expect(fetchConfig).toHaveBeenCalledWith('config.json');
  });

  it('fails with a clear message when config.json is missing', async () => {
    const fetchConfig = vi.fn().mockResolvedValue(new Response('', { status: 404 }));

    await expect(loadAppConfig(fetchConfig)).rejects.toThrow(
      'config.json could not be loaded (404)',
    );
  });

  it('fails when an API base URL is missing', async () => {
    const fetchConfig = vi
      .fn()
      .mockResolvedValue(new Response(JSON.stringify({ usersApiUrl: 'http://users' })));

    await expect(loadAppConfig(fetchConfig)).rejects.toThrow(
      'config.json must set usersApiUrl and tasksApiUrl',
    );
  });
});
