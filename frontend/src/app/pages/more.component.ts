import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../shared/api.service';
import { IconComponent } from '../shared/icon.component';
@Component({selector:'tf-more',imports:[RouterLink,IconComponent],template:`<h1 class="visually-hidden">Daha Fazla</h1><nav class="more-navigation" aria-label="Diğer sayfalar">@if(api.user()?.role!=='Administrator'){<a routerLink="/reviews"><tf-icon name="review"/>Hoca Kontrolü<span>›</span></a><a routerLink="/reminders"><tf-icon name="bell"/>Hatırlatıcılar<span>›</span></a>}<a [routerLink]="api.user()?.role==='Administrator'?'/admin/settings':'/settings'"><tf-icon name="settings"/>Ayarlar<span>›</span></a><button class="danger" (click)="api.logout()"><tf-icon name="logout"/>Çıkış Yap</button></nav>`})
export class MoreComponent {api=inject(ApiService);}
