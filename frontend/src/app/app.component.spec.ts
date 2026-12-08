import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { AppComponent } from './app.component';

describe('Bağlantı bilgileri page', () => {
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  it('shows loading, then a verified API response', async () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Bağlantı kontrol ediliyor');
    http.expectOne('/api/health').flush({ status: 'healthy', service: 'cloud-project-api', version: '1' });
    await fixture.whenStable();
    expect(fixture.nativeElement.querySelector('[data-testid="backend-status"]').textContent).toContain('Bağlandı');
  });

  it('shows an error and recovers after retry', async () => {
    const fixture = TestBed.createComponent(AppComponent);
    http.expectOne('/api/health').flush({}, { status: 503, statusText: 'Ulaşılamıyor' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Ulaşılamıyor');
    fixture.nativeElement.querySelector('button').click();
    http.expectOne('/api/health').flush({ status: 'healthy', service: 'cloud-project-api', version: '1' });
    await fixture.whenStable();
    expect(fixture.componentInstance.backendState()).toBe('connected');
  });

  it('rejects malformed responses instead of reporting false connectivity', () => {
    const fixture = TestBed.createComponent(AppComponent);
    http.expectOne('/api/health').flush({ status: 'healthy' });
    expect(fixture.componentInstance.backendState()).toBe('error');
  });
});
