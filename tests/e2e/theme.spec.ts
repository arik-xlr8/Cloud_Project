import { test,expect,Page } from '../../frontend/node_modules/@playwright/test';
import { login,logout,adminPassword,patient,appointment,procedure,localDate,evidence,snapshot } from './helpers';
import path from 'node:path';

async function alignedPreferences(page:Page) {
  const controls=page.locator('.preference-switches .switch-control');
  await expect(controls).toHaveCount(2);
  const first=await controls.nth(0).boundingBox(),second=await controls.nth(1).boundingBox();
  expect(first).not.toBeNull();expect(second).not.toBeNull();
  expect(second!.y-first!.y-first!.height).toBeGreaterThanOrEqual(7);
  for(const control of await controls.all()) {
    const track=await control.locator('.switch-track').boundingBox(),label=await control.locator('.switch-label').boundingBox();
    expect(label!.x-track!.x-track!.width).toBeGreaterThanOrEqual(11);
  }
  const save=await page.getByRole('button',{name:'Tercihleri kaydet',exact:true}).boundingBox();
  expect(save!.y-second!.y-second!.height).toBeGreaterThanOrEqual(16);
}

test('Dark appearance preserves aquatic accents, persists across reload and keeps settings controls separate',async({page})=>{
  test.setTimeout(180000);const errors:string[]=[];page.on('pageerror',e=>errors.push(e.name));
  await login(page);await page.goto('/settings');
  const toggle=page.getByRole('switch',{name:'Koyu tema',exact:true});
  await expect(toggle).not.toBeChecked();
  const save=page.getByRole('button',{name:'Tercihleri kaydet',exact:true});
  const primary=await save.evaluate(el=>getComputedStyle(el).backgroundColor);
  const before=[await page.getByRole('switch',{name:'1 gün önce',exact:true}).isChecked(),await page.getByRole('switch',{name:'1 saat önce',exact:true}).isChecked()];
  await page.getByRole('switch',{name:'1 gün önce',exact:true}).setChecked(!before[0]);await save.click();await expect(page.locator('.toast')).toContainText('Tercihler kaydedildi');await page.reload();await expect(page.getByRole('switch',{name:'1 gün önce',exact:true})).toBeChecked({checked:!before[0]});
  await page.getByRole('switch',{name:'1 gün önce',exact:true}).setChecked(before[0]);await save.click();
  await toggle.focus();await page.keyboard.press('Space');await expect(page.locator('html')).toHaveAttribute('data-theme','dark');
  await expect(save).toHaveCSS('background-color',primary);
  await page.reload();await expect(toggle).toBeChecked();await expect(page.locator('html')).toHaveCSS('color-scheme','dark');
  const contrasts=await page.evaluate(()=>{
    const rgb=(color:string)=>color.match(/[\d.]+/g)!.slice(0,3).map(Number);
    const luminance=(color:string)=>rgb(color).map(v=>{const c=v/255;return c<=.04045?c/12.92:((c+.055)/1.055)**2.4;}).reduce((sum,c,i)=>sum+c*[.2126,.7152,.0722][i],0);
    return ['.appearance-card h2','.appearance-card .muted','.appearance-card .switch-label','.preference-switches .switch-label','button.primary'].map(selector=>{
      const element=document.querySelector<HTMLElement>(selector)!;let parent:HTMLElement|null=element;
      while(parent&&getComputedStyle(parent).backgroundColor==='rgba(0, 0, 0, 0)')parent=parent.parentElement;
      const foreground=luminance(getComputedStyle(element).color),background=luminance(getComputedStyle(parent!).backgroundColor);
      return {selector,ratio:(Math.max(foreground,background)+.05)/(Math.min(foreground,background)+.05)};
    });
  });
  for(const check of contrasts)expect(check.ratio,check.selector+' dark text contrast').toBeGreaterThanOrEqual(4.5);
  const p=await patient(page,'Demo Tema');const date=localDate(5);const a=await appointment(page,p.id,date);const proc=await procedure(page,p.id,a.id,date);
  const routes=[['/settings','settings'],['/overview','overview'],['/patients','patients'],['/patients/'+p.id,'profile'],['/appointments?date='+date,'calendar'],['/appointments/new','appointment-form'],['/procedures/'+proc.id,'procedure-detail'],['/procedures/new?appointmentId='+a.id,'odontogram'],['/reviews','reviews'],['/reminders','reminders']];
  for(const width of [320,390,1366,1920]) {
    await page.setViewportSize({width,height:900});
    for(const [route,name] of routes) {
      await page.goto(route);await expect(page.locator('h1')).toBeVisible();await expect(page.locator('.loading')).toHaveCount(0);
      await expect(page.locator('html')).toHaveAttribute('data-theme','dark');
      if(name==='settings')await alignedPreferences(page);
      if(name==='odontogram'){await page.locator('[data-tooth="11"]').click();await expect(page.locator('[data-tooth="11"] .tooth-number')).toHaveCSS('color','rgb(110, 231, 197)');}
      // Large white UI surfaces must not remain in the dark theme. Images keep their original pixels.
      const brightSurfaces=await page.evaluate(()=>Array.from(document.querySelectorAll<HTMLElement>('body *')).filter(el=>{
        const rect=el.getBoundingClientRect(),style=getComputedStyle(el),rgb=style.backgroundColor.match(/[\d.]+/g)?.map(Number);
        return rect.width>40&&rect.height>20&&style.visibility!=='hidden'&&style.display!=='none'&&rgb&&rgb.length>=3&&(rgb.length===3||rgb[3]>.9)&&rgb.slice(0,3).every(value=>value>190);
      }).map(el=>el.tagName+'.'+el.className));
      expect(brightSurfaces,name+' has no unthemed white surfaces').toEqual([]);
      await snapshot(page,`dark-${name}-${width}`);
    }
  }
  await page.goto('/settings');await expect(save).toHaveCSS('background-color',primary);
  await logout(page);await expect(page.locator('html')).toHaveAttribute('data-theme','dark');await expect(page.locator('.login-story')).toHaveCSS('filter','none');
  await page.screenshot({path:path.join(evidence,'dark-login.png'),fullPage:true});
  await login(page,'arık',adminPassword);await page.goto('/admin/settings');await expect(toggle).toBeChecked();await snapshot(page,'dark-admin-settings');
  await toggle.uncheck();await expect(page.locator('html')).toHaveAttribute('data-theme','light');await page.reload();await expect(toggle).not.toBeChecked();await expect(page.locator('body')).toHaveCSS('background-color','rgb(255, 255, 255)');
  expect(errors).toEqual([]);
});

test('Appearance can change when browser storage is unavailable',async({page})=>{
  await page.addInitScript(()=>Object.defineProperty(window,'localStorage',{get(){throw new DOMException('Unavailable','SecurityError');}}));
  const errors:string[]=[];page.on('pageerror',e=>errors.push(e.name));await login(page);await page.goto('/settings');
  const toggle=page.getByRole('switch',{name:'Koyu tema',exact:true});await toggle.check();await expect(page.locator('html')).toHaveAttribute('data-theme','dark');await toggle.uncheck();await expect(page.locator('html')).toHaveAttribute('data-theme','light');expect(errors).toEqual([]);
});
