import { DOCUMENT, Injectable, inject, signal } from '@angular/core';

@Injectable({providedIn:'root'})
export class ThemeService {
  private document=inject(DOCUMENT);
  readonly dark=signal(this.document.documentElement.dataset['theme']==='dark');

  setDark(enabled:boolean):void {
    const theme=enabled?'dark':'light';
    this.dark.set(enabled);
    this.document.documentElement.dataset['theme']=theme;
    this.document.documentElement.style.colorScheme=theme;
    try { this.document.defaultView?.localStorage.setItem('tooth-fairy-theme',theme); }
    catch { /* The current session can still change appearance. */ }
  }
}
