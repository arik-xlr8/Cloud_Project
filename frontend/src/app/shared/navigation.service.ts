import { Injectable, inject } from '@angular/core';
import { Location } from '@angular/common';
import { Router, NavigationStart, NavigationEnd } from '@angular/router';
import { filter, take } from 'rxjs';

@Injectable({providedIn:'root'})
export class NavigationService {
  router=inject(Router);location=inject(Location);
  private current=this.location.path();private scroll=new Map<string,number>();
  constructor(){this.router.events.subscribe(event=>{
    if(event instanceof NavigationStart)this.scroll.set(this.current,window.scrollY);
    if(event instanceof NavigationEnd){this.current=this.location.path();if(event.urlAfterRedirects==='/login')this.scroll.clear();}
  });}
  go(url:string):void{void this.router.navigateByUrl(url,{state:{returnTo:this.location.path(),returnId:history.state?.navigationId}});}
  returnState():Record<string,unknown>{return{returnTo:this.location.path(),returnId:history.state?.navigationId};}
  back(fallback:string):void{
    const state=history.state;
    if(state?.returnId&&typeof state.returnTo==='string'&&state.returnTo.startsWith('/')&&!state.returnTo.startsWith('//'))this.location.back();
    else void this.router.navigateByUrl(fallback,{replaceUrl:true});
  }
  saved(destination:string):void{const state=history.state;
    const previous=typeof state?.returnTo==='string'&&state.returnTo.startsWith('/')&&!state.returnTo.startsWith('//')?new URL(state.returnTo,location.origin):null;
    const target=new URL(destination,location.origin);
    if(previous&&state?.returnId&&previous.pathname===target.pathname){
      // Keep the existing detail entry, including its filters, and apply an
      // explicitly requested destination tab after returning to that entry.
      for(const [key,value] of target.searchParams)previous.searchParams.set(key,value);
      const restored=previous.pathname+previous.search;
      if(restored!==state.returnTo)this.router.events.pipe(filter(event=>event instanceof NavigationEnd),take(1)).subscribe(()=>void this.router.navigateByUrl(restored,{replaceUrl:true,state:this.location.getState() as Record<string,unknown>}));
      this.location.back();
    }else void this.router.navigateByUrl(destination,{replaceUrl:true,state:{returnTo:state?.returnTo,returnId:state?.returnId}});
  }
  query(values:Record<string,string|boolean>,path:string):void{const url=new URL(this.location.path(),location.origin);if(url.pathname!==path)return;for(const [key,value] of Object.entries(values)){if(value==='')url.searchParams.delete(key);else url.searchParams.set(key,String(value));}const next=url.pathname+url.search;this.location.replaceState(next,'',this.location.getState());this.current=next;}
  restore():void{const y=this.scroll.get(this.location.path())??0;requestAnimationFrame(()=>requestAnimationFrame(()=>window.scrollTo({top:y,behavior:'instant'})));}
}
