import { Component, inject } from '@angular/core';
import { SwitchComponent } from './switch.component';
import { ThemeService } from './theme.service';

@Component({selector:'tf-appearance',imports:[SwitchComponent],template:`
  <section class="card appearance-card">
    <h2>Görünüm</h2>
    <p class="muted small">Açık veya koyu tema kullanın. Tercihiniz bu tarayıcıda saklanır.</p>
    <tf-switch label="Koyu tema" [checked]="theme.dark()" (checkedChange)="theme.setDark($event)"/>
  </section>
`,styles:[':host{display:block;min-width:0}']})
export class AppearanceComponent {theme=inject(ThemeService);}
