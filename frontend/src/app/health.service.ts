import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, timeout } from 'rxjs';
import { environment } from '../environments/environment';

export interface HealthResponse {
  status: 'healthy';
  service: 'cloud-project-api';
  version: '1';
}

@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly http = inject(HttpClient);

  check() {
    return this.http.get<unknown>(`${environment.apiBaseUrl}/health`).pipe(
      timeout(5000),
      map((value): HealthResponse => {
        if (typeof value !== 'object' || value === null ||
            !('status' in value) || value.status !== 'healthy' ||
            !('service' in value) || value.service !== 'cloud-project-api' ||
            !('version' in value) || value.version !== '1') {
          throw new Error('Unexpected health response.');
        }
        return { status: 'healthy', service: 'cloud-project-api', version: '1' };
      }),
    );
  }
}
