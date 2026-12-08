import { AnalyticsService } from './analytics.service';
import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpHeaders, HttpEventType } from '@angular/common/http';
import { Router } from '@angular/router';
import { firstValueFrom, filter, tap } from 'rxjs';
import { Attachment, Page, Patient, Session, User } from './models';
import { RUNTIME_CONFIG } from './runtime-config';
import { EntraService } from './entra.service';

@Injectable({providedIn:'root'})
export class ApiService {
  private http=inject(HttpClient);
  private analytics=inject(AnalyticsService);
  private router=inject(Router);
  private config=inject(RUNTIME_CONFIG);
  private entra=inject(EntraService);
  readonly cloud=!!this.config.apiOrigin;
  readonly microsoftEnabled=this.entra.configured;
  readonly memorySession=this.config.transport==='bearer';
  private access='';private renewal='';private accessExpires=0;private authMethod='local';
  private refreshing?:Promise<void>;
  private token='';
  readonly user=signal<User|null>(null);
  readonly notice=signal('');
  readonly unread=signal(0);
  readonly patients=signal<Record<string,Patient>>({});
  private revision=-1;
  private ready=false;
  private workspaceReady=false;
  private url(path:string):string{return `${this.config.apiOrigin}/api/v1${path}`;}
  private accept(s:Session):void{this.user.set(s.user);this.authMethod=s.authMethod;this.access=s.accessToken??'';this.renewal=s.refreshToken??'';this.accessExpires=Date.parse(s.accessExpiresAt??'');this.ready=true;}
  private async headers(anonymous=false):Promise<HttpHeaders>{
    let headers=new HttpHeaders();if(this.memorySession)headers=headers.set('X-Session-Transport','bearer');
    if(anonymous)return headers;
    if(this.memorySession&&this.renewal&&Date.now()>this.accessExpires-30_000){
      this.refreshing??=this.refresh().finally(()=>{this.refreshing=undefined;});await this.refreshing;
    }
    if(this.authMethod==='entra'){headers=headers.set('Authorization','Bearer '+await this.entra.token());if(this.memorySession)headers=headers.set('X-App-Session',this.access);}
    else if(this.memorySession&&this.access)headers=headers.set('Authorization','Bearer '+this.access);
    return headers;
  }
  private async refresh():Promise<void>{
    try{let headers=await this.headers(true);if(this.authMethod==='entra')headers=headers.set('Authorization','Bearer '+await this.entra.token());
      this.accept(await firstValueFrom(this.http.post<Session>(this.url('/auth/refresh'),{refreshToken:this.renewal},{headers,withCredentials:false})));
    }catch(e){this.clear();void this.router.navigateByUrl('/login');throw e;}
  }
  async csrf():Promise<void> {if(this.memorySession)return;const r=await firstValueFrom(this.http.get<{token:string}>(this.url('/auth/csrf'),{withCredentials:true}));this.token=r.token;}
  async restore():Promise<void> {if(this.ready)return;try{const s=await this.get<Session>('/auth/me');this.user.set(s.user);}catch{/* Anonymous session. */}this.ready=true;}
  async login(username:string,password:string):Promise<User>{await this.csrf();const s=await this.send<Session>('POST','/auth/login',{username,password});this.accept(s);await this.csrf();return s.user;}
  async microsoftLogin():Promise<User>{const token=await this.entra.popup();await this.csrf();const headers=(await this.headers(true)).set('Authorization','Bearer '+token).set('X-CSRF-Token',this.token);const s=await firstValueFrom(this.http.post<Session>(this.url('/auth/entra/session'),{},{headers,withCredentials:!this.memorySession}));this.accept(s);await this.csrf();return s.user;}
  async linkMicrosoft(password:string):Promise<void>{const accessToken=await this.entra.popup();await this.send('POST','/auth/reauthenticate',{password});await this.send('POST','/auth/link-entra',{accessToken});}
  async logout():Promise<void>{try{await this.send('POST','/auth/logout',{});}finally{this.clear();await this.router.navigateByUrl('/login');}}
  clear():void{this.analytics.consent(false);this.access='';this.renewal='';this.accessExpires=0;this.authMethod='local';this.entra.clear();this.user.set(null);this.unread.set(0);this.patients.set({});this.revision=-1;this.token='';this.ready=true;this.workspaceReady=false;}
  async initializeWorkspace():Promise<void>{if(this.workspaceReady||this.user()?.role!=='Orthodontist'||this.user()?.mustChangePassword)return;await this.send('POST','/preferences/initialize',{});this.workspaceReady=true;}
  async get<T>(path:string):Promise<T>{try{return await firstValueFrom(this.http.get<T>(this.url(path),{headers:await this.headers(),withCredentials:!this.memorySession}));}catch(e){this.handleUnauthorized(e,path);throw e;}}
  async all<T>(path:string):Promise<T[]>{const items:T[]=[];let cursor:string|null=null;do{const q:string=cursor?`${path}${path.includes('?')?'&':'?'}cursor=${encodeURIComponent(cursor)}`:path;const page:Page<T>=await this.get<Page<T>>(q);items.push(...page.items);cursor=page.nextCursor;}while(cursor);return items;}
  async refreshReminders():Promise<void>{if(this.user()?.role!=='Orthodontist'||this.user()?.mustChangePassword)return;const r=await this.send<{unreadCount:number}>('POST','/reminders/refresh',{});this.unread.set(r.unreadCount);}
  async upload(patientId:string,file:File,category:string,procedureId:string,key:string,progress:(value:number)=>void):Promise<Attachment>{
    if(this.cloud){
      const digest=new Uint8Array(await crypto.subtle.digest('SHA-256',await file.arrayBuffer()));const sha256=btoa(String.fromCharCode(...digest));
      const a=await this.send<{attachment:Attachment;upload:{url:string;fields:Record<string,string>}}>('POST',`/patients/${patientId}/attachments/authorize`,{category,procedureId:procedureId||null,contentType:file.type,sizeBytes:file.size,sha256},undefined,key);
      if(a.attachment.status==='ready'){progress(100);return a.attachment;}
      const target=new URL(a.upload.url);if(target.protocol!=='https:'||!target.hostname.endsWith('.s3.eu-north-1.amazonaws.com'))throw new Error('Güvenli yükleme adresi doğrulanamadı.');
      const form=new FormData();for(const [name,value] of Object.entries(a.upload.fields))form.append(name,value);form.append('file',file);
      // Deliberately no API authentication headers or cookies on the S3 request.
      await firstValueFrom(this.http.post(a.upload.url,form,{withCredentials:false,responseType:'text',observe:'events',reportProgress:true}).pipe(tap(event=>{if(event.type===HttpEventType.UploadProgress)progress(event.total?Math.round(100*event.loaded/event.total):0);}),filter(event=>event.type===HttpEventType.Response)));
      progress(100);let row=a.attachment;
      for(let i=0;i<30&&row.status==='processing';i++){await new Promise(resolve=>setTimeout(resolve,1000));row=await this.get<Attachment>(`/attachments/${row.id}`);}return row;
    }
    if(!this.token)await this.csrf();const q=new URLSearchParams({category});if(procedureId)q.set('procedureId',procedureId);const response=await firstValueFrom(this.http.post<Attachment>(this.url(`/patients/${patientId}/attachments/upload?${q}`),file,{headers:{'Content-Type':file.type,'X-CSRF-Token':this.token,'Idempotency-Key':key},observe:'events',reportProgress:true}).pipe(tap(event=>{if(event.type===HttpEventType.UploadProgress)progress(event.total?Math.round(100*event.loaded/event.total):0);}),filter(event=>event.type===HttpEventType.Response)));return response.body!;
  }
  async imageLink(id:string,variant:string):Promise<string>{return this.cloud?(await this.get<{url:string}>(`/attachments/${id}/content-link?variant=${variant}`)).url:this.url(`/attachments/${id}/content?variant=${variant}`);}
  async send<T=unknown>(method:string,path:string,body:unknown,etag?:string,key?:string):Promise<T>{
    if(!this.token)await this.csrf();
    let headers=(await this.headers(path==='/auth/login')).set('X-CSRF-Token',this.token).set('Idempotency-Key',key??crypto.randomUUID());if(etag)headers=headers.set('If-Match',etag);
    try{const result=await firstValueFrom(this.http.request<T>(method,this.url(path),{body,headers,withCredentials:!this.memorySession}));const summary=result as {warning?:{patientId:string};activeWarningCount?:number;countsRevision?:number};if(summary?.warning&&typeof summary.activeWarningCount==='number'&&typeof summary.countsRevision==='number'){const p=this.patients()[summary.warning.patientId];if(p)this.mergePatients([{...p,activeWarningCount:summary.activeWarningCount,countsRevision:summary.countsRevision}],summary.countsRevision);}return result;}catch(e){this.handleUnauthorized(e,path);throw e;}
  }
  private handleUnauthorized(e:unknown,path:string):void{if(e instanceof HttpErrorResponse&&e.status===401&&path!=='/auth/login'&&path!=='/auth/reauthenticate'){this.clear();void this.router.navigateByUrl('/login');}}
  message(error:unknown):string {if(error instanceof HttpErrorResponse)return error.error?.title??(error.status===0?'Sunucuya ulaşılamadı. Bağlantıyı kontrol edip yeniden deneyin.':'İşlem tamamlanamadı. Yeniden deneyin.');return error instanceof Error?error.message:'İşlem tamamlanamadı.';}
  success(message='Kaydedildi.'):void {this.notice.set(message);setTimeout(()=>this.notice.set(''),5000);}
  mergePatients(items:Patient[],revision:number):void{if(revision<this.revision)return;this.revision=revision;this.patients.update(current=>({...current,...Object.fromEntries(items.map(p=>[p.id,p]))}));}
  async patientList(query=''):Promise<Page<Patient>>{const r=await this.get<Page<Patient>>(`/patients${query}`);this.mergePatients(r.items,r.countsRevision??0);return r;}
}
