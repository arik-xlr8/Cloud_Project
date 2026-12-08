import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { describe,it,expect,vi } from 'vitest';
import { RowLinkDirective } from './row-link.directive';
import { NavigationService } from './navigation.service';
import { SwitchComponent } from './switch.component';
@Component({imports:[RowLinkDirective,SwitchComponent],template:`<div tfRowLink="/procedures/example"><span>İşlem</span><button>İç işlem</button><tf-switch label="Hocaya gösterilecek" [(checked)]="checked" [disabled]="disabled()"/></div>`})
class Host {checked=false;disabled=signal(false);}
describe('Accessible shared interactions',()=>{
  function setup(){const go=vi.fn();TestBed.configureTestingModule({providers:[{provide:NavigationService,useValue:{go}}]});const fixture=TestBed.createComponent(Host);fixture.detectChanges();return{fixture,go,element:fixture.nativeElement as HTMLElement};}
  it('opens the entire row with pointer and Enter',()=>{const {element,go}=setup();element.querySelector('span')!.click();element.querySelector('[tfRowLink]')!.dispatchEvent(new KeyboardEvent('keydown',{key:'Enter',bubbles:true}));expect(go).toHaveBeenCalledTimes(2);expect(go).toHaveBeenCalledWith('/procedures/example');});
  it('isolates nested buttons and switches from the row action',()=>{const {element,fixture,go}=setup();element.querySelector('button')!.click();element.querySelector('input')!.click();fixture.detectChanges();expect(go).not.toHaveBeenCalled();expect(fixture.componentInstance.checked).toBe(true);expect(element.querySelector('input')!.getAttribute('role')).toBe('switch');});
  it('announces the switch label and applies disabled state',()=>{const {element,fixture}=setup();fixture.componentInstance.disabled.set(true);fixture.changeDetectorRef.markForCheck();fixture.detectChanges();const input=element.querySelector('input')!;expect(input.getAttribute('aria-label')).toBe('Hocaya gösterilecek');expect(input.disabled).toBe(true);input.click();expect(fixture.componentInstance.checked).toBe(false);});
});
