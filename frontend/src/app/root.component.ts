import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ApiService } from './shared/api.service';
@Component({selector:'app-root',imports:[RouterOutlet],template:'<router-outlet/>@if(api.notice()){<div class="toast" role="status">✓ {{api.notice()}}</div>}'})
export class RootComponent {api=inject(ApiService);}
