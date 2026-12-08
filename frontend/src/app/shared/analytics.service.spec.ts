import { TestBed } from '@angular/core/testing';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AnalyticsService } from './analytics.service';
import { RUNTIME_CONFIG } from './runtime-config';

describe('Aggregate analytics consent boundary', () => {
  let analytics: AnalyticsService;
  function setup(id: string | undefined = 'G-SYNTHETIC') {
    TestBed.configureTestingModule({providers:[{provide:RUNTIME_CONFIG,useValue:{apiOrigin:'',transport:'cookie',analyticsMeasurementId:id}}]});
    return analytics = TestBed.inject(AnalyticsService);
  }
  afterEach(() => analytics?.consent(false));
  it('never creates a tag or frame before explicit consent', () => {
    setup().record('dashboard_opened');
    expect(document.getElementById('tf-analytics')).toBeNull();
  });
  it('fails closed for a missing or malformed measurement ID', () => {
    setup('invalid').consent(true); analytics.record('dashboard_opened');
    expect(analytics.enabled()).toBe(false);
    expect(document.getElementById('tf-analytics')).toBeNull();
  });
  it('does not retroactively collect actions preceding consent', () => {
    setup().record('dashboard_opened'); analytics.consent(true);
    expect(document.getElementById('tf-analytics')).toBeNull();
  });
  it('loads an empty fixed document and sends only an allowlisted action', () => {
    setup().consent(true); analytics.record('dashboard_opened');
    const frame = document.getElementById('tf-analytics') as HTMLIFrameElement;
    expect(frame.getAttribute('sandbox')).toBe('allow-scripts allow-same-origin');
    expect(frame.getAttribute('src')).toBe('/analytics.html');
    expect(frame.referrerPolicy).toBe('no-referrer');
    expect(document.querySelector('script[src*="googletagmanager"]')).toBeNull();
    const send = vi.spyOn(frame.contentWindow!, 'postMessage');
    window.dispatchEvent(new MessageEvent('message',{data:'tf-analytics-ready',source:frame.contentWindow}));
    expect(send).toHaveBeenCalledExactlyOnceWith({type:'tf-app-action',measurementId:'G-SYNTHETIC',action:'dashboard_opened'},location.origin);
  });
  it('rejects unallowlisted runtime actions and foreign messages', () => {
    setup().consent(true);
    expect(() => analytics.record('patient_opened' as 'dashboard_opened')).toThrow();
    analytics.record('dashboard_opened');
    const frame = document.getElementById('tf-analytics') as HTMLIFrameElement;
    const send = vi.spyOn(frame.contentWindow!, 'postMessage');
    window.dispatchEvent(new MessageEvent('message',{data:'tf-analytics-ready',source:window}));
    expect(send).not.toHaveBeenCalled();
  });
  it('withdrawal destroys the tag context and discards queued actions', () => {
    setup().consent(true); analytics.record('dashboard_opened');
    const frame = document.getElementById('tf-analytics') as HTMLIFrameElement;
    const tagWindow = frame.contentWindow as unknown as Record<string, unknown>;
    analytics.consent(false);
    expect(tagWindow['ga-disable-G-SYNTHETIC']).toBe(true);
    analytics.record('dashboard_opened');
    window.dispatchEvent(new MessageEvent('message',{data:'tf-analytics-ready',source:frame.contentWindow}));
    expect(document.getElementById('tf-analytics')).toBeNull();
    analytics.consent(true);
    expect(document.getElementById('tf-analytics')).toBeNull();
  });
});
