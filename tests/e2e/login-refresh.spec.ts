import { test,expect } from '../../frontend/node_modules/@playwright/test';
import { doctorPassword,adminPassword } from './helpers';

for(const account of [
  {origin:'https://127.0.0.1:4200',username:'gözler',password:doctorPassword,loader:'loadOverview',destination:'/overview'},
  {origin:'https://localhost:4200',username:'arık',password:adminPassword,loader:'loadAdmin',destination:'/admin/overview'},
])test(`Sign-in refreshes an outdated login tab on ${account.origin}`,async({page})=>{
  let staleBundleServed=false;
  const staleRequests:string[]=[],errors:string[]=[];
  page.on('pageerror',error=>errors.push(error.message));
  page.on('request',request=>{if(request.url().includes('chunk-removed-before-login.js'))staleRequests.push(request.url());});
  await page.route('**/main.js',async route=>{
    if(staleBundleServed){await route.continue();return;}
    const response=await route.fetch();
    const body=await response.text();
    // Emulate a tab opened before a rebuild removed its lazy page bundle.
    const pattern=new RegExp(`(${account.loader} = \\(\\) => import\\(")[^"]+("\\))`);
    expect(body).toMatch(pattern);
    staleBundleServed=true;
    await route.fulfill({response,body:body.replace(pattern,'$1/chunk-removed-before-login.js$2')});
  });
  await page.goto(account.origin+'/login');
  await page.getByLabel('Kullanıcı adı',{exact:true}).fill(account.username);
  await page.getByLabel('Şifre',{exact:true}).fill(account.password);
  const freshDocument=page.waitForResponse(response=>response.request().isNavigationRequest()&&response.url()===account.origin+account.destination);
  await page.getByRole('button',{name:'Giriş Yap',exact:true}).click();
  expect((await freshDocument).status()).toBe(200);
  await expect(page).toHaveURL(account.origin+account.destination);
  await expect(page.locator('tf-shell')).toBeVisible();
  await expect(page.locator('.loading')).toHaveCount(0);
  await expect(page.getByRole('heading',{name:'Genel Bakış',exact:true})).toBeAttached();
  expect(staleBundleServed).toBe(true);
  expect(staleRequests).toEqual([]);
  expect(errors).toEqual([]);
  await page.reload();
  await expect(page).toHaveURL(account.origin+account.destination);
  await expect(page.locator('tf-shell')).toBeVisible();
});
