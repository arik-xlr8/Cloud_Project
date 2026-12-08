import { provideHttpClient, withXhr } from '@angular/common/http';
import { bootstrapApplication } from '@angular/platform-browser';
import { RootComponent } from './app/root.component';
import { provideRouter } from '@angular/router';
import { routes } from './app/routes';

bootstrapApplication(RootComponent, { providers: [provideHttpClient(withXhr()),provideRouter(routes)] })
  .catch(() => console.error('Frontend initialization failed.'));
