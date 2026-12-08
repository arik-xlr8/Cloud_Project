import { Directive, ElementRef, HostListener, inject, input } from '@angular/core';
import { NavigationService } from './navigation.service';
@Directive({selector:'[tfRowLink]',host:{'tabindex':'0','role':'link','class':'interactive-row'}})
export class RowLinkDirective {
  tfRowLink=input.required<string>();private nav=inject(NavigationService);private element=inject(ElementRef<HTMLElement>);
  @HostListener('click',['$event']) click(event:MouseEvent):void{if(event.defaultPrevented||event.button!==0||this.nested(event))return;this.nav.go(this.tfRowLink());}
  @HostListener('keydown.enter',['$event']) enter(event:Event):void{if(event.target===this.element.nativeElement){event.preventDefault();this.nav.go(this.tfRowLink());}}
  private nested(event:Event):boolean{const target=event.target as Element;return target!==this.element.nativeElement&&!!target.closest('a,button,input,select,textarea,label,summary,[role="switch"]');}
}
