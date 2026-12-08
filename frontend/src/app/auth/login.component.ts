import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiService } from '../shared/api.service';
import { IconComponent } from '../shared/icon.component';
@Component({selector:'tf-login',imports:[FormsModule,RouterLink,IconComponent],template:`
<main class="login-layout">
  <section class="login-story"><a class="brand" routerLink="/login"><img src="/assets/tooth-fairy-icon.svg" alt=""/><span>Tooth Fairy<small>Ortodonti takip sistemi</small></span></a>
    <div class="story-content"><span class="eyebrow">DAHA DÜZENLİ BİR KLİNİK GÜNÜ</span><h1>Her gülümsemenin<br/>ardında, iyi bir takip.</h1><p>Hastalarınız, randevularınız ve tedavi süreçleriniz.<br/>Günlük iş akışınız, tek bir sakin çalışma alanında.</p>
      <div class="story-illustration" aria-hidden="true"><div class="illustration-orbit"></div><img src="/assets/tooth-fairy-icon.svg" alt=""/><span class="floating-note"><tf-icon name="check"/> Düzenli takip</span><span class="floating-note second"><tf-icon name="calendar"/> Planlı günler</span></div>
    </div>
  </section>
  <section class="login-form-area"><div class="login-card"><div class="mobile-brand"><img src="/assets/tooth-fairy-icon.svg" alt=""/><strong>Tooth Fairy</strong></div><span class="eyebrow">ÇALIŞMA ALANINIZA GİRİŞ</span><h2>Hoş geldiniz</h2><p class="muted">Gününüzü birlikte düzenleyelim.</p>
    <form (ngSubmit)="submit()"><label for="username">Kullanıcı adı</label><input id="username" name="username" [(ngModel)]="username" autocomplete="username" required maxlength="64" placeholder="Kullanıcı adınızı girin"/>
      <label for="password">Şifre</label><div class="password-field"><input id="password" name="password" [(ngModel)]="password" [type]="visible()?'text':'password'" autocomplete="current-password" required maxlength="128" placeholder="Şifrenizi girin"/><button type="button" (click)="visible.set(!visible())" [attr.aria-pressed]="visible()" [attr.aria-label]="visible()?'Şifreyi gizle':'Şifreyi göster'">{{visible()?'Gizle':'Göster'}}</button></div>
      @if(error()){<p role="alert" class="error">{{error()}}</p>}<button class="primary wide" type="submit" [disabled]="busy()">{{busy()?'Giriş yapılıyor…':'Giriş Yap'}} <tf-icon name="arrow"/></button>
    </form><div class="divider"><span>veya</span></div><button class="microsoft wide" type="button" (click)="microsoft()" [disabled]="busy()"><span class="ms-mark" aria-hidden="true"><i></i><i></i><i></i><i></i></span>Microsoft ile Giriş Yap</button>
    @if(!api.microsoftEnabled){<p class="small muted">Microsoft girişi henüz yapılandırılmadı.</p>}@if(microsoftInfo()){<p class="info" role="status">Microsoft girişi kullanılamıyor. Kullanıcı adı ve şifrenizle giriş yapabilirsiniz.</p>}
    <div class="login-security"><tf-icon name="shield"/><span>Size özel çalışma alanı<br/><small>Kayıtlarınız hesabınıza bağlı tutulur.</small></span></div>
  </div><a class="small muted" routerLink="/foundation">Bağlantı durumu</a></section>
</main>`})
export class LoginComponent {
  api=inject(ApiService);router=inject(Router);username='';password='';visible=signal(false);busy=signal(false);error=signal('');microsoftInfo=signal(false);
  async microsoft():Promise<void>{if(!this.api.microsoftEnabled){this.microsoftInfo.set(true);return;}this.busy.set(true);this.error.set('');try{const u=await this.api.microsoftLogin();await this.router.navigateByUrl(u.role==='Administrator'?'/admin/overview':'/overview');}catch(e){this.error.set(this.api.message(e));}finally{this.busy.set(false);}}
  async submit():Promise<void>{if(this.busy())return;this.busy.set(true);this.error.set('');try{const u=await this.api.login(this.username,this.password);this.password='';// A login tab may predate a local rebuild; fetch a fresh document before loading protected pages.
      const target=u.mustChangePassword?'/account/change-password':u.role==='Administrator'?'/admin/overview':'/overview';if(this.api.cloud)await this.router.navigateByUrl(target);else window.location.replace(target);}catch(e){this.error.set(this.api.message(e));this.password='';}finally{this.busy.set(false);}}
}
