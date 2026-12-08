import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { describe,it,expect,vi } from 'vitest';
import { ApiService } from './api.service';
import { AnalyticsService } from './analytics.service';
import { EntraService } from './entra.service';
import { RUNTIME_CONFIG,validateConfig } from './runtime-config';
async function settle(){for(let i=0;i<12;i++)await Promise.resolve();}
const origin='https://local.execute-api.eu-north-1.amazonaws.com';
describe('Provider URL memory sessions',()=>{
  function setup(){TestBed.configureTestingModule({providers:[provideHttpClient(),provideHttpClientTesting(),provideRouter([]),{provide:RUNTIME_CONFIG,useValue:{apiOrigin:origin,transport:'bearer'}},{provide:EntraService,useValue:{configured:false,clear:vi.fn()}}]});return {api:TestBed.inject(ApiService),http:TestBed.inject(HttpTestingController)};}
  it('never sends cookies or persists access/renewal credentials',async()=>{
    const {api,http}=setup();const local=vi.spyOn(Storage.prototype,'setItem');const pending=api.login('synthetic','synthetic');await settle();
    const request=http.expectOne(origin+'/api/v1/auth/login');expect(request.request.withCredentials).toBe(false);expect(request.request.headers.get('X-Session-Transport')).toBe('bearer');
    request.flush({user:{id:'test',role:'Orthodontist'},authMethod:'local',accessToken:'memory-access',refreshToken:'memory-refresh',accessExpiresAt:new Date(Date.now()+300000).toISOString()});await pending;
    const next=api.get('/auth/me');await Promise.resolve();const me=http.expectOne(origin+'/api/v1/auth/me');expect(me.request.headers.get('Authorization')).toBe('Bearer memory-access');expect(me.request.withCredentials).toBe(false);me.flush({});await next;
    expect(local).not.toHaveBeenCalled();api.clear();const cleared=api.get('/auth/me');await Promise.resolve();const anonymous=http.expectOne(origin+'/api/v1/auth/me');expect(anonymous.request.headers.has('Authorization')).toBe(false);anonymous.flush({});await cleared;local.mockRestore();http.verify();
  });
  it('serializes simultaneous renewal to avoid refresh-token replay',async()=>{
    const {api,http}=setup();const login=api.login('synthetic','synthetic');await settle();http.expectOne(origin+'/api/v1/auth/login').flush({user:{id:'test'},authMethod:'local',accessToken:'expired',refreshToken:'one-use',accessExpiresAt:new Date(Date.now()-1000).toISOString()});await login;
    const one=api.get('/patients');const two=api.get('/preferences');await settle();
    const renewal=http.expectOne(origin+'/api/v1/auth/refresh');expect(renewal.request.body).toEqual({refreshToken:'one-use'});expect(renewal.request.headers.has('Authorization')).toBe(false);renewal.flush({user:{id:'test'},authMethod:'local',accessToken:'rotated',refreshToken:'replacement',accessExpiresAt:new Date(Date.now()+300000).toISOString()});
    for(let i=0;i<12;i++)await Promise.resolve();
    for(const path of ['/patients','/preferences']){const r=http.expectOne(origin+'/api/v1'+path);expect(r.request.headers.get('Authorization')).toBe('Bearer rotated');r.flush({});}await Promise.all([one,two]);http.verify();
  });
  it('rejects non-HTTPS or path-containing runtime API origins',()=>{
    expect(()=>validateConfig({apiOrigin:'http://api.example',transport:'bearer'})).toThrow();expect(()=>validateConfig({apiOrigin:'https://api.example/path',transport:'cookie'})).toThrow();
  });
  it('revokes analytics consent when the authenticated session is cleared',()=>{
    const {api,http}=setup();
    const analytics=TestBed.inject(AnalyticsService);
    const revoke=vi.spyOn(analytics,'consent');
    api.clear();
    expect(revoke).toHaveBeenCalledExactlyOnceWith(false);
    expect(analytics.enabled()).toBe(false);
    http.verify();
  });
});
