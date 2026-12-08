import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideHttpClient } from '@angular/common/http';
import { describe, it, expect } from 'vitest';
import { LoginComponent } from './login.component';
describe('Turkish login',()=>{
  it('keeps password hidden until an explicit visibility action',()=>{TestBed.configureTestingModule({providers:[provideRouter([]),provideHttpClient()]});const f=TestBed.createComponent(LoginComponent);f.detectChanges();expect(f.nativeElement.querySelector('#password').type).toBe('password');f.nativeElement.querySelector('[aria-label="Şifreyi göster"]').click();f.detectChanges();expect(f.nativeElement.querySelector('#password').type).toBe('text');expect(f.nativeElement.textContent).toContain('Microsoft girişi henüz yapılandırılmadı.');});
});
