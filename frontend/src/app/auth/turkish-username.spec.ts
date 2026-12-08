import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { LoginComponent } from './login.component';
import { AdminComponent } from '../pages/admin.component';
import { NavigationService } from '../shared/navigation.service';
import { EntraService } from '../shared/entra.service';
import { RUNTIME_CONFIG } from '../shared/runtime-config';

const usernames=['arık','gözler','çağrı','ışık','şükrü','özge'];
const origin='https://synthetic-api.invalid';
async function settle(){for(let i=0;i<12;i++)await Promise.resolve();}
function setup(admin=false){
  TestBed.configureTestingModule({providers:[provideHttpClient(),provideHttpClientTesting(),provideRouter([]),
    {provide:RUNTIME_CONFIG,useValue:{apiOrigin:origin,transport:'bearer'}},
    {provide:EntraService,useValue:{configured:false}},
    {provide:NavigationService,useValue:{saved:vi.fn(),back:vi.fn()}},
    ...(admin?[{provide:ActivatedRoute,useValue:{snapshot:{data:{view:'users',action:'create'},queryParamMap:convertToParamMap({}),paramMap:convertToParamMap({})}}}]:[])]});
  vi.spyOn(TestBed.inject(Router),'navigateByUrl').mockResolvedValue(true);
  return TestBed.inject(HttpTestingController);
}

describe('Turkish username form and HTTP transport',()=>{
  it.each(usernames)('login sends %s without ASCII conversion or Unicode loss',async username=>{
    const http=setup();const f=TestBed.createComponent(LoginComponent);f.detectChanges();await f.whenStable();
    const input=f.nativeElement.querySelector('#username') as HTMLInputElement;
    input.value=username;input.dispatchEvent(new Event('input'));f.detectChanges();await f.whenStable();
    expect(input.validity.valid).toBe(true);
    f.componentInstance.password=crypto.randomUUID();
    const pending=f.componentInstance.submit();await settle();
    const request=http.expectOne(origin+'/api/v1/auth/login');
    expect(request.request.body.username).toBe(username);
    request.flush({user:{id:'synthetic',username,role:'Administrator',mustChangePassword:false},authMethod:'local'});
    await pending;http.verify();
  });

  it.each(usernames)('administrator create and edit send %s unchanged',async username=>{
    const http=setup(true);const f=TestBed.createComponent(AdminComponent);f.detectChanges();await f.whenStable();
    const input=f.nativeElement.querySelector('#userName') as HTMLInputElement;
    input.value=username;input.dispatchEvent(new Event('input'));f.detectChanges();await f.whenStable();
    expect(input.validity.valid).toBe(true);
    f.componentInstance.form.displayName='Synthetic Account';
    f.componentInstance.form.password=f.componentInstance.form.confirmPassword=crypto.randomUUID();
    f.componentInstance.proof=crypto.randomUUID();
    const pending=f.componentInstance.save();await settle();
    http.expectOne(origin+'/api/v1/auth/reauthenticate').flush(null);await settle();
    const create=http.expectOne(origin+'/api/v1/admin/users');expect(create.request.body.username).toBe(username);
    const user={id:'synthetic',username,displayName:'Synthetic Account',role:'Orthodontist' as const,isActive:true,mustChangePassword:true,etag:'synthetic-etag',createdAt:'',updatedAt:''};
    create.flush(user);await pending;
    f.componentInstance.prepare('edit',user);f.componentInstance.form.username=username;
    const editing=f.componentInstance.save();await settle();
    http.expectOne(origin+'/api/v1/auth/reauthenticate').flush(null);await settle();
    const edit=http.expectOne(origin+'/api/v1/admin/users/synthetic');
    expect(edit.request.method).toBe('PUT');expect(edit.request.body.username).toBe(username);
    edit.flush(user);await editing;http.verify();
  });
});
