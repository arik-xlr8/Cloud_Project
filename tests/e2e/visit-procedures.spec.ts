import { test,expect } from '../../frontend/node_modules/@playwright/test';
import { login,patient,appointment,data,localDate } from './helpers';
import { mkdirSync } from 'node:fs';
import path from 'node:path';

test('Appointment is the entry point for multiple procedures, dates and completion',async({page})=>{
  await login(page);const p=await patient(page,'Demo Ziyaret');const a=await appointment(page,p.id,localDate(28));
  await page.goto('/procedures/new?patientId='+p.id);await expect(page).toHaveURL(/\/appointments\?patientId=/);
  await page.goto('/patients/'+p.id+'?tab=procedures');
  await page.getByRole('button',{name:'Randevudan işlem ekle →',exact:true}).click();
  await expect(page.getByRole('heading',{name:'Randevu geçmişi',exact:true})).toBeVisible();
  await page.locator('.list-row').filter({hasText:'Ortodontik kontrol'}).click();
  await expect(page).toHaveURL(new RegExp('/appointments/'+a.id+'$'));
  for(const category of ['category:procedure:2','category:procedure:4']) {
    await page.getByRole('button',{name:'İşlem ekle',exact:true}).click();
    await expect(page.locator('.visit-context')).toContainText('Demo Ziyaret');
    await expect(page.getByLabel('Planlanan tarih',{exact:true})).toHaveCount(0);
    await expect(page.getByLabel('Hasta',{exact:true})).toHaveCount(0);
    await page.getByLabel('İşlem türü',{exact:true}).selectOption(category);
    await page.getByLabel('Klinik notlar',{exact:true}).fill('Sentetik ziyaret notu');
    await page.getByRole('button',{name:'Kaydet',exact:true}).click();
    await expect(page).toHaveURL(new RegExp('/appointments/'+a.id+'$'));
  }
  await expect(page.locator('.visit-procedure')).toHaveCount(2);
  const cards=(await data(page,'GET','/appointments/'+a.id)).linkedProcedures;
  const first=cards.find((item:{procedureCategoryId:string})=>item.procedureCategoryId==='category:procedure:2');
  const second=cards.find((item:{procedureCategoryId:string})=>item.procedureCategoryId==='category:procedure:4');
  await page.getByRole('button',{name:'Braket uygulaması işlemini tamamla',exact:true}).click();
  await page.getByRole('button',{name:'Tamamlandı olarak kaydet',exact:true}).click();
  await expect(page.getByRole('heading',{name:'İşlem ayrıntıları'})).toBeVisible();
  const completed=await data(page,'GET','/procedures/'+first.id);
  await page.goto('/appointments/'+a.id);await page.getByRole('button',{name:'Düzenle',exact:true}).click();
  await page.getByLabel('Tarih',{exact:true}).fill(localDate(29));await page.getByRole('button',{name:'Kaydet',exact:true}).click();
  await expect(page).toHaveURL(new RegExp('/appointments/'+a.id+'$'));
  expect((await data(page,'GET','/procedures/'+second.id)).plannedDate).toBe(localDate(29));
  const historical=await data(page,'GET','/procedures/'+first.id);expect(historical.plannedDate).toBe(completed.plannedDate);expect(historical.completedAt).toBe(completed.completedAt);
  const evidence=path.resolve('..','.cache/visit-refactor/screenshots');mkdirSync(evidence,{recursive:true});
  for(const width of [320,390,768,1366]) {
    await page.setViewportSize({width,height:900});await page.goto('/appointments/'+a.id);
    await expect(page.locator('.visit-procedure')).toHaveCount(2);expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);
    await page.screenshot({path:path.join(evidence,`visit-${width}.png`),fullPage:true});
    await page.getByRole('button',{name:'İşlem ekle',exact:true}).click();await expect(page.getByRole('heading',{name:'Yeni işlem',exact:true})).toBeVisible();
    expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);await page.screenshot({path:path.join(evidence,`new-procedure-${width}.png`),fullPage:true});
    await page.getByRole('button',{name:'Geri',exact:true}).click();await expect(page).toHaveURL(new RegExp('/appointments/'+a.id+'$'));
  }
  await page.getByRole('button',{name:'İptal et',exact:true}).click();await expect(page.getByRole('button',{name:'İşlem ekle',exact:true})).toHaveCount(0);
  await expect(page.getByRole('button',{name:'Ark teli değişimi işlemini tamamla',exact:true})).toHaveCount(0);
  expect((await data(page,'GET','/procedures/'+second.id)).status).toBe('planned');
  await page.goto('/procedures?patientId='+p.id);await expect(page.getByRole('button',{name:'İşlem ekle',exact:true})).toHaveCount(0);await expect(page.locator('tr.interactive-row')).toHaveCount(2);
});
