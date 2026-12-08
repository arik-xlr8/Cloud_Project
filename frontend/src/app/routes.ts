import { inject } from '@angular/core';
import { CanActivateFn, Routes, Router, Route } from '@angular/router';
import { ApiService } from './shared/api.service';
import { ShellComponent } from './shell.component';
import { LoginComponent } from './auth/login.component';
import { PasswordComponent } from './auth/password.component';
const loadAdmin=()=>import('./pages/admin.component').then(module=>module.AdminComponent);
const loadPatients=()=>import('./pages/patients.component').then(module=>module.PatientsComponent);
const loadAppointments=()=>import('./pages/appointments.component').then(module=>module.AppointmentsComponent);
const loadReminders=()=>import('./pages/reminders.component').then(module=>module.RemindersComponent);
const loadProcedures=()=>import('./pages/procedures.component').then(module=>module.ProceduresComponent);
const loadOverview=()=>import('./pages/overview.component').then(module=>module.OverviewComponent);
const loadMore=()=>import('./pages/more.component').then(module=>module.MoreComponent);
const loadSettings=()=>import('./pages/settings.component').then(module=>module.SettingsComponent);
import { AppComponent } from './app.component';
const guard:CanActivateFn=async(route,state)=>{const api=inject(ApiService),router=inject(Router);await api.restore();const u=api.user();if(!u)return router.parseUrl('/login');if(u.mustChangePassword&&!state.url.startsWith('/account/change-password'))return router.parseUrl('/account/change-password');const admin=route.data['admin'];if(admin!==undefined&&admin!==(u.role==='Administrator'))return router.parseUrl(u.role==='Administrator'?'/admin/overview':'/overview');await api.initializeWorkspace();return true;};

function screen(path:string,loadComponent:NonNullable<Route['loadComponent']>,data:Record<string,unknown>={}):Route{return{path,loadComponent,data:{admin:false,...data},canActivate:[guard]};}
export const routes:Routes=[{path:'login',component:LoginComponent},{path:'foundation',component:AppComponent},{path:'',component:ShellComponent,canActivate:[guard],children:[
  {path:'account/change-password',component:PasswordComponent},
  screen('admin/overview',loadAdmin,{admin:true,view:'overview'}),
  screen('admin/users/new',loadAdmin,{admin:true,view:'users',action:'create'}),
  ...['edit','reset','status'].map(action=>screen('admin/users/:id/'+action,loadAdmin,{admin:true,view:'users',action})),
  screen('admin/users/:id',loadAdmin,{admin:true,view:'users',action:'detail'}),
  screen('admin/users',loadAdmin,{admin:true,view:'users'}),
  screen('admin/settings',loadAdmin,{admin:true,view:'settings'}),screen('admin/more',loadMore,{admin:true}),
  screen('patients/new',loadPatients,{action:'create'}),
  screen('patients/:id/edit',loadPatients,{action:'edit'}),screen('patients/:id/archive',loadPatients,{action:'archive'}),
  screen('patients/:id/warnings/new',loadPatients,{action:'warning'}),
  screen('patients/:id/warnings/:warningId/withdraw',loadPatients,{action:'withdraw'}),
  screen('patients/:id/warnings/:warningId',loadPatients,{action:'warningDetail'}),
  screen('patients/:id/attachments/new',loadPatients,{action:'attachmentNew'}),
  screen('patients/:id/attachments/:attachmentId/remove',loadPatients,{action:'attachmentRemove'}),
  screen('patients/:id/attachments/:attachmentId',loadPatients,{action:'attachmentDetail'}),
  screen('patients/:id',loadPatients),screen('patients',loadPatients),
  screen('appointments/new',loadAppointments,{action:'create'}),
  screen('appointments/:id/edit',loadAppointments,{action:'edit'}),
  screen('appointments/:id/replan',loadAppointments,{action:'replan'}),
  screen('appointments/:id',loadAppointments,{action:'detail'}),screen('appointments',loadAppointments),
  screen('procedures/new',loadProcedures,{action:'create'}),
  ...['edit','complete','review'].map(action=>screen('procedures/:id/'+action,loadProcedures,{action})),
  screen('procedures/:id',loadProcedures,{action:'detail'}),screen('procedures',loadProcedures),
  screen('reviews',loadProcedures,{review:true}),screen('reminders',loadReminders),
  screen('settings/categories/new',loadSettings,{action:'create'}),screen('settings/categories/:id/edit',loadSettings,{action:'edit'}),
  screen('settings',loadSettings),screen('more',loadMore),screen('overview',loadOverview),
  {path:'',pathMatch:'full',redirectTo:'overview'}
]},{path:'**',redirectTo:'overview'}];
