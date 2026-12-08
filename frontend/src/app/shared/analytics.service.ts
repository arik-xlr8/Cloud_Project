import { Injectable, inject, signal } from '@angular/core';
import { RUNTIME_CONFIG } from './runtime-config';

/** Aggregate actions only; the tag runs in a fixed, empty document. */
@Injectable({providedIn:'root'})
export class AnalyticsService {
  private readonly id = inject(RUNTIME_CONFIG).analyticsMeasurementId;
  readonly configured = !!this.id && /^G-[A-Z0-9]+$/.test(this.id);
  readonly enabled = signal(false);
  private frame?: HTMLIFrameElement;
  private pending = 0;
  private ready = false;

  constructor() {
    window.addEventListener('message', event => {
      if (event.source !== this.frame?.contentWindow || event.data !== 'tf-analytics-ready' || !this.enabled()) return;
      this.ready = true;
      while (this.pending > 0) { this.pending--; this.send(); }
    });
  }
  consent(allowed: boolean): void {
    this.enabled.set(allowed && this.configured);
    if (!this.enabled()) {
      this.pending = 0;
      this.ready = false;
      if (this.frame?.contentWindow && this.id) {
        // Stop unload/engagement sends before destroying Google's execution context.
        (this.frame.contentWindow as unknown as Record<string, unknown>)['ga-disable-' + this.id] = true;
      }
      this.frame?.remove();
      this.frame = undefined;
      for (const cookie of document.cookie.split(';')) {
        const name = cookie.trim().split('=')[0];
        if (name.startsWith('tf_analytics_')) document.cookie = `${name}=; Max-Age=0; Path=/; SameSite=Strict; Secure`;
      }
    }
  }
  record(action: 'dashboard_opened'): void {
    if (action !== 'dashboard_opened') throw new Error('Unsupported analytics action');
    if (!this.enabled()) return;
    if (this.ready) { this.send(); return; }
    this.pending++;
    if (this.frame) return;
    const frame = document.createElement('iframe');
    frame.id = 'tf-analytics';
    frame.title = 'İsteğe bağlı kullanım ölçümü';
    frame.hidden = true;
    frame.referrerPolicy = 'no-referrer';
    // gtag requires a non-opaque origin. This is DOM hygiene, not an origin boundary.
    frame.setAttribute('sandbox', 'allow-scripts allow-same-origin');
    frame.src = '/analytics.html';
    this.frame = frame;
    document.body.appendChild(frame);
  }
  private send(): void {
    if (!this.enabled()) return;
    this.frame?.contentWindow?.postMessage({type:'tf-app-action', measurementId:this.id, action:'dashboard_opened'}, location.origin);
  }
}
