import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Location } from '@angular/common';
import { describe,it,expect } from 'vitest';
import { NavigationService } from './navigation.service';

describe('Route-owned query state',()=>{
  it('ignores a late calendar update after navigating to appointment detail',()=>{
    TestBed.configureTestingModule({providers:[provideRouter([])]});
    const location=TestBed.inject(Location);const nav=TestBed.inject(NavigationService);
    location.replaceState('/appointments/example');
    nav.query({date:'2026-12-08',view:'month'},'/appointments');
    expect(location.path()).toBe('/appointments/example');
  });
  it('updates list filters without replacing the safe return history state',()=>{
    TestBed.configureTestingModule({providers:[provideRouter([])]});
    const location=TestBed.inject(Location);const nav=TestBed.inject(NavigationService);
    location.replaceState('/patients','',{navigationId:7,returnTo:'/overview',returnId:6});
    nav.query({search:'Demo',warningFilter:'withWarnings'},'/patients');
    expect(location.path()).toContain('warningFilter=withWarnings');
    expect(location.getState()).toEqual({navigationId:7,returnTo:'/overview',returnId:6});
  });
});
