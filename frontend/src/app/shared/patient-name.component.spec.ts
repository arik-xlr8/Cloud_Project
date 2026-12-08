import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { describe,it,expect } from 'vitest';
import { PatientNameComponent } from './patient-name.component';
import { Patient } from './models';
describe('Persisted patient warning indicator',()=>{
  for(const linked of [true,false])it(`renders the patient name ${linked?'linked by default':'as plain text'} while keeping warnings linked`,()=>{
    TestBed.configureTestingModule({providers:[provideRouter([]),provideHttpClient()]});
    const f=TestBed.createComponent(PatientNameComponent);
    f.componentRef.setInput('patient',{id:'synthetic',displayName:'Demo Hasta',activeWarningCount:1} as Patient);
    if(!linked)f.componentRef.setInput('linked',false);
    f.detectChanges();
    const label=f.nativeElement.querySelector('.patient-label');
    expect(label.textContent).toBe('Demo Hasta');
    expect(label.tagName).toBe(linked?'A':'SPAN');
    expect(label.getAttribute('href')).toBe(linked?'/patients/synthetic':null);
    expect(f.nativeElement.querySelector('.warning-indicator').getAttribute('href')).toBe('/patients/synthetic?tab=warnings');
  });
  for(const count of [0,1,2,3,5,6,8])it(`renders exact accessible count ${count}`,()=>{TestBed.configureTestingModule({providers:[provideRouter([]),provideHttpClient()]});const f=TestBed.createComponent(PatientNameComponent);f.componentRef.setInput('patient',{id:'synthetic',displayName:'Demo Hasta',activeWarningCount:count} as Patient);f.detectChanges();expect(f.nativeElement.querySelectorAll('.warning-dot').length).toBe(Math.min(count,5));expect(f.nativeElement.querySelector('.warning-overflow')?.textContent??'').toBe(count>5?`+${count-5}`:'');if(count>0){const indicator=f.nativeElement.querySelector('.warning-indicator');expect(indicator.getAttribute('aria-label')).toBe(`${count} aktif uyarı`);indicator.dispatchEvent(new FocusEvent('focus'));f.detectChanges();expect(f.nativeElement.querySelector('[role=tooltip]').textContent).toContain(`${count} aktif uyarı`);indicator.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape'}));f.detectChanges();expect(f.nativeElement.querySelector('[role=tooltip]')).toBeNull();}else expect(f.nativeElement.querySelector('.warning-indicator')).toBeNull();});
});
