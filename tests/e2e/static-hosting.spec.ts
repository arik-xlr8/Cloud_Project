import { test,expect } from '../../frontend/node_modules/@playwright/test';
import { createServer,request as httpsRequest,Server } from 'node:https';
import { readFileSync,existsSync } from 'node:fs';
import path from 'node:path';
import type { AddressInfo } from 'node:net';

let server:Server;let origin:string;
const root=path.resolve('..');const assets=path.join(root,'frontend/dist/cloud-project/browser');
test.beforeAll(async()=>{
  server=createServer({key:readFileSync(path.join(root,'.local/tls/localhost.key')),cert:readFileSync(path.join(root,'.local/tls/localhost.crt'))},(request,response)=>{
    const pathname=new URL(request.url!,'https://localhost').pathname;
    if(pathname.startsWith('/api/')){
      // Local test TLS only; never used by production deployment code.
      const proxy=httpsRequest({hostname:'localhost',port:5443,path:request.url,method:request.method,rejectUnauthorized:false,headers:{...request.headers,host:'localhost:5443'}},upstream=>{response.writeHead(upstream.statusCode!,upstream.headers);upstream.pipe(response);});
      proxy.on('error',()=>{response.writeHead(502);response.end();});request.pipe(proxy);return;
    }
    const target=path.resolve(assets,'.'+pathname);const allowed=target.startsWith(assets+path.sep);const present=allowed&&existsSync(target)&&path.extname(target)!=='';
    const filename=present?target:path.join(assets,'index.html');const mime:Record<string,string>={'.html':'text/html','.js':'application/javascript','.css':'text/css','.svg':'image/svg+xml','.png':'image/png','.ico':'image/x-icon'};
    response.writeHead(present?200:404,{'Content-Type':mime[path.extname(filename)]??'application/octet-stream','Cache-Control':'no-store'});response.end(readFileSync(filename));
  });
  await new Promise<void>(resolve=>server.listen(0,'127.0.0.1',resolve));origin='https://127.0.0.1:'+(server.address() as AddressInfo).port;
});
test.afterAll(async()=>{await new Promise<void>((resolve,reject)=>server.close(error=>error?reject(error):resolve()));});
test('Compiled Angular handles Blob-style 404 deep links and protected-route refresh',async({page})=>{
  const failures:string[]=[];page.on('pageerror',error=>failures.push(error.message));
  const response=await page.goto(origin+'/patients/synthetic');expect(response?.status()).toBe(404);await expect(page).toHaveURL(origin+'/login');await expect(page.getByLabel('Kullanıcı adı',{exact:true})).toBeVisible();
  await page.reload();await expect(page.getByRole('button',{name:'Giriş Yap',exact:true})).toBeVisible();expect(failures).toEqual([]);
});
test('MSAL callback is a real static document and its bridge is separate from Angular routing',async({request})=>{
  const callback=await request.get(origin+'/auth-bridge.html');expect(callback.status()).toBe(200);const html=await callback.text();expect(html).toContain('/auth-bridge.js');expect(html).not.toContain('app-root');
  const bridge=await request.get(origin+'/auth-bridge.js');expect(bridge.status()).toBe(200);expect(bridge.headers()['content-type']).toContain('javascript');expect((await bridge.body()).length).toBeGreaterThan(1000);
});
