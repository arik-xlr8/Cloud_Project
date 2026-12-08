import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute,convertToParamMap,provideRouter } from '@angular/router';
import { describe,it,expect,vi } from 'vitest';
import { AppointmentsComponent } from './appointments.component';
import { ApiService } from '../shared/api.service';
import { NavigationService } from '../shared/navigation.service';
describe('Appointment calendar and associations',()=>{
  async function setup(detail=false){
    const appointment={id:'appointment',patientId:'patient',patient:{id:'patient',displayName:'Demo Hasta',activeWarningCount:0,countsRevision:1},startAt:'2026-12-08T12:00:00Z',endAt:'2026-12-08T12:30:00Z',durationMinutes:30,purpose:'Kontrol',status:'planned',reminderOffsetsMinutes:[],linkedProcedures:[{id:'one',name:'İlk muayene',scope:'wholeMouth',selectedTeeth:[],status:'planned',reviewPending:false},{id:'two',name:'Braket uygulaması',scope:'selectedTeeth',selectedTeeth:[11,21],status:'inProgress',reviewPending:true}]};
    const api={get:vi.fn().mockImplementation(async()=>structuredClone(appointment)),all:vi.fn().mockResolvedValue([]),refreshReminders:vi.fn().mockResolvedValue(undefined),mergePatients:vi.fn(),patients:signal({}),message:String};
    TestBed.configureTestingModule({providers:[provideRouter([]),{provide:ActivatedRoute,useValue:{snapshot:{data:detail?{action:'detail'}:{},paramMap:convertToParamMap(detail?{id:'appointment'}:{}),queryParamMap:convertToParamMap({date:'2026-12-08'})}}},{provide:ApiService,useValue:api},{provide:NavigationService,useValue:{query:vi.fn(),restore:vi.fn(),returnState:()=>({}),location:{path:()=>'/appointments'}}}]});
    const fixture=TestBed.createComponent(AppointmentsComponent);await fixture.whenStable();fixture.detectChanges();return{fixture,appointment};
  }
  it('opens the monthly view and preserves date through view changes',async()=>{const {fixture}=await setup();const c=fixture.componentInstance;expect(c.view()).toBe('month');expect(c.days()).toHaveLength(42);c.changeView('week');expect(c.anchor()).toBe('2026-12-08');expect(c.days()).toHaveLength(7);c.changeView('day');expect(c.days()).toEqual(['2026-12-08']);await fixture.whenStable();});
  it('shows multiple linked procedure names, teeth and pending review',async()=>{const {fixture}=await setup(true);const text=fixture.nativeElement.textContent as string;expect(text).toContain('Randevunun işlemleri');expect(text).toContain('Braket uygulaması');expect(text).toContain('11, 21');expect(text).toContain('Hoca kontrolü bekliyor');expect(fixture.nativeElement.querySelectorAll('.linked-procedure')).toHaveLength(2);});
  it('removes association indicators when a refreshed response has no links',async()=>{const {fixture,appointment}=await setup(true);appointment.linkedProcedures=[];await fixture.componentInstance.begin();fixture.detectChanges();expect(fixture.nativeElement.querySelectorAll('.linked-procedure')).toHaveLength(0);expect(fixture.nativeElement.textContent).toContain('Bu randevuya bağlı işlem yok.');});
});
