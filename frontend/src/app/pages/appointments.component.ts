import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ApiService } from '../shared/api.service';
import { Appointment, Patient, dateLabel, labels, today } from '../shared/models';
import { calendarDays, dayAdd, intersects } from '../shared/calendar';
import { PatientNameComponent } from '../shared/patient-name.component';
import { DialogComponent } from '../shared/dialog.component';
import { IconComponent } from '../shared/icon.component';
import { NavigationService } from '../shared/navigation.service';
import { RowLinkDirective } from '../shared/row-link.directive';
import { SwitchComponent } from '../shared/switch.component';
import { defaultSameDayTime, reminderError } from '../shared/reminder-time';

@Component({selector:'tf-appointments',imports:[FormsModule,RouterLink,PatientNameComponent,DialogComponent,IconComponent,RowLinkDirective,SwitchComponent],templateUrl:'./appointments.component.html'})
export class AppointmentsComponent {
  api=inject(ApiService);route=inject(ActivatedRoute);nav=inject(NavigationService);date=dateLabel;labels=labels;
  action=this.route.snapshot.data['action'] as string|undefined;
  view=signal(this.route.snapshot.queryParamMap.get('view')??'month');anchor=signal(this.route.snapshot.queryParamMap.get('date')??today());
  appointments=signal<Appointment[]>([]);patients=signal<Patient[]>([]);selected=signal<Appointment|null>(null);
  patientFilter=this.route.snapshot.queryParamMap.get('patientId')??'';status=this.route.snapshot.queryParamMap.get('status')??'';
  loading=signal(true);error=signal('');saving=signal(false);formError=signal('');
  form={patientId:this.patientFilter,date:this.anchor(),time:'10:00',durationMinutes:30,purpose:'Ortodontik kontrol',notes:''};
  remindersEnabled=true;oneDay=true;oneHour=true;sameDay=false;sameDayTime='08:00';custom=false;customAt='';private key=crypto.randomUUID();
  constructor(){if(!['day','week','month'].includes(this.view()))this.view.set('month');if(!/^\d{4}-\d{2}-\d{2}$/.test(this.anchor()))this.anchor.set(today());void this.begin();}
  async begin():Promise<void>{try{
    if(this.route.snapshot.queryParamMap.get('new')==='true'&&!this.action){this.nav.saved('/appointments/new'+(this.patientFilter?'?patientId='+this.patientFilter:''));return;}
    const id=this.route.snapshot.paramMap.get('id')??this.route.snapshot.queryParamMap.get('sourceId');
    if(id&&!this.action){this.nav.saved('/appointments/'+id);return;}
    if(id){const a=await this.api.get<Appointment>('/appointments/'+id);this.selected.set(a);this.api.mergePatients([a.patient],a.patient.countsRevision);this.form={patientId:a.patientId,date:this.localDate(a.startAt),time:this.time(a.startAt),durationMinutes:a.durationMinutes,purpose:a.purpose,notes:a.notes??''};this.oneDay=a.reminderOffsetsMinutes.includes(1440);this.oneHour=a.reminderOffsetsMinutes.includes(60);this.sameDay=!!a.sameDayReminderTime;this.sameDayTime=a.sameDayReminderTime??defaultSameDayTime(this.form.time);this.custom=!!a.customReminderAt;this.customAt=a.customReminderAt?this.localDate(a.customReminderAt)+'T'+this.time(a.customReminderAt):'';}
    if(this.action==='create'){const p=await this.api.get<{defaultReminderOffsetsMinutes:number[]}>('/preferences');this.oneDay=p.defaultReminderOffsetsMinutes.includes(1440);this.oneHour=p.defaultReminderOffsetsMinutes.includes(60);}
    this.remindersEnabled=!this.noReminder();
    if(this.action!=='detail')this.patients.set(await this.api.all<Patient>('/patients?archived=all&pageSize=100'));
    if(!this.action)await this.load();
  }catch(e){this.error.set(this.api.message(e));}finally{this.loading.set(false);this.nav.restore();}}
  days():string[]{return calendarDays(this.anchor(),this.view());}
  dayItems(day:string):Appointment[]{return this.appointments().filter(a=>intersects(a.startAt,a.endAt,day));}
  hasLinked(day:string):boolean{return this.dayItems(day).some(a=>a.linkedProcedures.length>0);}
  localDate(value:string):string{return new Intl.DateTimeFormat('sv-SE',{timeZone:'Europe/Istanbul'}).format(new Date(value));}
  time(value:string):string{return new Intl.DateTimeFormat('tr-TR',{hour:'2-digit',minute:'2-digit',timeZone:'Europe/Istanbul'}).format(new Date(value));}
  period():string{const d=new Date(this.anchor()+'T12:00:00+03:00');return this.view()==='day'?this.date(this.anchor()):this.view()==='month'?new Intl.DateTimeFormat('tr-TR',{month:'long',year:'numeric',timeZone:'Europe/Istanbul'}).format(d):this.date(this.days()[0])+' – '+this.date(this.days()[6]);}
  isToday(day:string):boolean{return day===today();}
  persist():void{this.nav.query({date:this.anchor(),view:this.view(),patientId:this.patientFilter,status:this.status},'/appointments');}
  async load():Promise<void>{this.loading.set(true);this.error.set('');this.persist();try{const days=this.days();const q=new URLSearchParams({from:days[0]+'T00:00:00+03:00',to:dayAdd(days.at(-1)!,1)+'T00:00:00+03:00',pageSize:'100'});if(this.patientFilter)q.set('patientId',this.patientFilter);if(this.status)q.set('status',this.status);const rows=await this.api.all<Appointment>('/appointments?'+q);this.appointments.set(rows);for(const a of rows)this.api.mergePatients([a.patient],a.patient.countsRevision);await this.api.refreshReminders();}catch(e){this.error.set(this.api.message(e));}finally{this.loading.set(false);}}
  selectDay(day:string):void{const oldMonth=this.anchor().slice(0,7);this.anchor.set(day);this.persist();if(oldMonth!==day.slice(0,7))void this.load();}
  showDay(day:string):void{this.anchor.set(day);this.changeView('day');}
  changeView(view:string):void{this.view.set(view);void this.load();}
  move(direction:number):void{if(this.view()==='month'){const d=new Date(this.anchor()+'T12:00:00+03:00');d.setUTCDate(1);d.setUTCMonth(d.getUTCMonth()+direction);this.anchor.set(this.localDate(d.toISOString()));}else this.anchor.set(dayAdd(this.anchor(),direction*(this.view()==='week'?7:1)));void this.load();}
  goToday():void{this.anchor.set(today());void this.load();}
  create():void{this.nav.go('/appointments/new?date='+this.anchor()+(this.patientFilter?'&patientId='+this.patientFilter:''));}
  back():void{this.nav.back((this.action==='edit'||this.action==='replan')&&this.selected()?'/appointments/'+this.selected()!.id:'/appointments');}
  noReminder():boolean{return !this.oneDay&&!this.oneHour&&!this.sameDay&&!this.custom;}
  enableSameDay():void{if(this.sameDay)this.sameDayTime=defaultSameDayTime(this.form.time);}
  timeChanged():void{if(this.sameDay&&this.sameDayTime>=this.form.time)this.sameDayTime=defaultSameDayTime(this.form.time);}
  async save():Promise<void>{
    if(this.saving())return;
    this.formError.set('');
    const sameDayReminderTime=this.remindersEnabled&&this.sameDay?this.sameDayTime:null;
    const customReminder=this.remindersEnabled&&this.custom?this.customAt:null;
    const invalid=reminderError(this.form.date,this.form.time,sameDayReminderTime,customReminder);
    if(invalid){this.formError.set(invalid);return;}
    this.saving.set(true);
    try{
      const a=this.selected();
      const body={patientId:this.form.patientId,startAt:this.form.date+'T'+this.form.time+':00+03:00',durationMinutes:this.form.durationMinutes,purpose:this.form.purpose,notes:this.form.notes,reminderOffsetsMinutes:this.remindersEnabled?[...(this.oneDay?[1440]:[]),...(this.oneHour?[60]:[])]:[],sameDayReminderTime,customReminderAt:customReminder?customReminder+':00+03:00':null};
      const saved=await this.api.send<Appointment>(a?'PUT':'POST',a?'/appointments/'+a.id:'/appointments',body,a?.etag,this.key);
      this.api.success('Randevu kaydedildi.');this.nav.saved('/appointments/'+saved.id);
    }catch(e){this.formError.set(this.api.message(e));}finally{this.saving.set(false);}
  }
  async replan():Promise<void>{const a=this.selected();if(!a||this.saving())return;this.saving.set(true);this.formError.set('');try{await this.api.send<Appointment>('POST','/appointments/'+a.id+'/status',{status:'planned',startAt:this.form.date+'T'+this.form.time+':00+03:00',durationMinutes:this.form.durationMinutes},a.etag);this.api.success('Randevu yeniden planlandı.');this.nav.saved('/appointments/'+a.id);}catch(e){this.formError.set(this.api.message(e));}finally{this.saving.set(false);}}
  async setStatus(status:string):Promise<void>{const a=this.selected();if(!a||this.saving())return;this.saving.set(true);try{this.selected.set(await this.api.send<Appointment>('POST','/appointments/'+a.id+'/status',{status},a.etag));this.api.success('Randevu durumu güncellendi.');await this.api.refreshReminders();}catch(e){this.formError.set(this.api.message(e));}finally{this.saving.set(false);}}
}
