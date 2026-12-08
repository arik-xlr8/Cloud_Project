import {TestBed} from '@angular/core/testing';
import {describe,it,expect} from 'vitest';
import {OdontogramComponent} from './odontogram.component';
describe('Original FDI odontogram',()=>{
  it('renders all 32 teeth in correct orientation and four distinct families',()=>{const f=TestBed.createComponent(OdontogramComponent);f.detectChanges();expect([...f.nativeElement.querySelectorAll('.tooth')].map((x:Element)=>Number(x.getAttribute('data-tooth')))).toEqual([18,17,16,15,14,13,12,11,21,22,23,24,25,26,27,28,48,47,46,45,44,43,42,41,31,32,33,34,35,36,37,38]);expect(new Set([11,13,14,16].map(n=>f.componentInstance.shape(n))).size).toBe(4);});
  it('multi-selection, single-selection, clearing and whole-mouth stay consistent',()=>{const f=TestBed.createComponent(OdontogramComponent);const c=f.componentInstance;c.toggle(11);c.toggle(21);expect(c.selection()).toEqual([11,21]);c.setSingle(true);expect(c.selection()).toHaveLength(1);c.toggle(36);expect(c.selection()).toEqual([36]);c.wholeMouth();expect(c.selection()).toEqual([]);expect(c.scope()).toBe('wholeMouth');});
});
