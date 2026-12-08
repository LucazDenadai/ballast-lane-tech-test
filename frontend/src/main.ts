import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';
import { APP_CONFIG, loadAppConfig } from './app/core/api/app-config';

loadAppConfig()
  .then((config) =>
    bootstrapApplication(App, {
      providers: [...appConfig.providers, { provide: APP_CONFIG, useValue: config }],
    }),
  )
  .catch((err) => {
    // Without config the app cannot reach its APIs: say so instead of leaving a blank page (ADR-0005).
    document.body.textContent = 'Task Board could not start. Please try again later.';
    console.error(err);
  });
