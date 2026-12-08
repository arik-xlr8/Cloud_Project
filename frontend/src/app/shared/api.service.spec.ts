import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { describe,it,expect } from 'vitest';
import { ApiService } from './api.service';
import { Patient } from './models';
describe('Owner clinical cache',()=>{
  function service(){TestBed.configureTestingModule({providers:[provideHttpClient(),provideRouter([])]});return TestBed.inject(ApiService);}
  it('keeps latest warning revision across mounted indicators',()=>{const api=service();const p={id:'synthetic',displayName:'Demo',activeWarningCount:3} as Patient;api.mergePatients([p],8);api.mergePatients([{...p,activeWarningCount:2}],9);api.mergePatients([{...p,activeWarningCount:4}],7);expect(api.patients()['synthetic'].activeWarningCount).toBe(2);});
  it('clears clinical cache and unread count on account switch',()=>{const api=service();api.mergePatients([{id:'synthetic',activeWarningCount:3} as Patient],8);api.unread.set(4);api.clear();expect(api.patients()).toEqual({});expect(api.unread()).toBe(0);});
});
