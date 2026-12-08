import { Component, inject } from '@angular/core';
import { AnalyticsService } from './analytics.service';
import { SwitchComponent } from './switch.component';
@Component({selector:'tf-analytics-consent',imports:[SwitchComponent],template:`@if(analytics.configured){<section class="card"><h2>Anonim kullanım ölçümü</h2><p class="muted small">İzin verirseniz bu sekmede yalnız genel bakış açılma sayısı Google Analytics ile paylaşılır. Hasta ve hesap bilgileri veya kişiye özel takip kimliği gönderilmez. Kısa süreli analiz çerezleri kullanılır. İzni istediğiniz zaman kapatabilirsiniz.</p><tf-switch label="Kullanım ölçümüne izin ver" [checked]="analytics.enabled()" (checkedChange)="analytics.consent($event)"/></section>}`})
export class AnalyticsConsentComponent {analytics=inject(AnalyticsService);}
