import { InjectionToken } from '@angular/core';

export interface RuntimeConfig {
  apiOrigin: string;
  transport: 'cookie'|'bearer';
  entra?: { tenantId: string; clientId: string; audience: string };
  analyticsMeasurementId?: string;
}
declare global { interface Window { __TOOTH_FAIRY__?: RuntimeConfig } }
export function validateConfig(value?: RuntimeConfig): RuntimeConfig {
  if(!value||!value.apiOrigin)return {apiOrigin:'',transport:'cookie'};
  const url=new URL(value.apiOrigin);
  if(url.protocol!=='https:'||url.origin!==value.apiOrigin||!['cookie','bearer'].includes(value.transport))throw new Error('Geçersiz uygulama yapılandırması.');
  const guid=/^[\da-f]{8}-(?:[\da-f]{4}-){3}[\da-f]{12}$/i;
  if(!value.entra||Object.values(value.entra).some(x=>!guid.test(x)))throw new Error('Microsoft giriş yapılandırması eksik.');
  return value;
}
export const RUNTIME_CONFIG=new InjectionToken<RuntimeConfig>('public runtime configuration',{providedIn:'root',factory:()=>validateConfig(window.__TOOTH_FAIRY__)});
