import { Component, input, output } from '@angular/core';
import { IconComponent } from './icon.component';
// A shared content frame for genuine Router screens, without a modal or overlay.
@Component({selector:'tf-workflow',imports:[IconComponent],template:`<section class="workflow-page"><header class="workflow-header"><button type="button" class="back-action" aria-label="Geri" (click)="dismiss.emit()"><tf-icon name="arrow"/><span>Geri</span></button><h1>{{title()}}</h1></header><div class="card workflow-body"><ng-content/></div></section>`})
export class DialogComponent {
  title=input.required<string>();dismiss=output<void>();
}
