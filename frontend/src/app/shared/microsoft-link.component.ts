import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService } from './api.service';
@Component({selector:'tf-microsoft-link',imports:[FormsModule],template:`<section class="card"><h2>Microsoft hesabı</h2>@if(api.microsoftEnabled){<p class="muted">Microsoft hesabınızı bu hesaba bağlayın.</p><form (ngSubmit)="link()"><label for="linkPassword">Mevcut şifre</label><input id="linkPassword" name="linkPassword" type="password" autocomplete="current-password" [(ngModel)]="password" required maxlength="128"/><button type="submit" [disabled]="busy()">Microsoft hesabını bağla</button></form>@if(error()){<p class="error" role="alert">{{error()}}</p>}}@else{<p class="muted">Microsoft hesabı bağlama henüz yapılandırılmadı.</p>}</section>`})
export class MicrosoftLinkComponent {
  api=inject(ApiService);password='';busy=signal(false);error=signal('');
  async link():Promise<void>{if(this.busy())return;this.busy.set(true);this.error.set('');try{await this.api.linkMicrosoft(this.password);this.api.success('Microsoft hesabı bağlandı.');}catch(e){this.error.set(this.api.message(e));}finally{this.password='';this.busy.set(false);}}
}
