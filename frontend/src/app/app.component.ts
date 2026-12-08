import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HealthService } from './health.service';

@Component({
  selector: 'app-root',
  standalone: true,
  templateUrl: './app.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppComponent {
  private readonly health = inject(HealthService);
  private readonly destroyRef = inject(DestroyRef);
  readonly backendState = signal<'loading' | 'connected' | 'error'>('loading');

  constructor() { this.refresh(); }

  refresh(): void {
    this.backendState.set('loading');
    this.health.check().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.backendState.set('connected'),
      error: () => this.backendState.set('error'),
    });
  }
}
