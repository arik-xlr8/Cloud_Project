import { test } from 'node:test';
import assert from 'node:assert/strict';
import proxy from './static-proxy.mjs';
const env={AZURE_ORIGIN:'https://tfwebdemo1234.z16.web.core.windows.net'};
test('clinical deep links become Azure index without cookies, authorization or query',async()=>{
  const original=globalThis.fetch;let forwarded;
  globalThis.fetch=async(url,options)=>{forwarded={url,options};return new Response('<html/>',{headers:{'Content-Type':'text/html','Set-Cookie':'must-not-forward=1'}});};
  try{const r=await proxy.fetch(new Request('https://toothfairy.project-domain.site/patients/synthetic?private=test',{headers:{Cookie:'secret=local',Authorization:'Bearer local'}}),env);assert.equal(forwarded.url.href,env.AZURE_ORIGIN+'/index.html');assert.equal(forwarded.options.headers.Cookie,undefined);assert.equal(forwarded.options.headers.Authorization,undefined);assert.equal(r.headers.get('Set-Cookie'),null);assert.equal(r.headers.get('Cache-Control'),'no-store');}finally{globalThis.fetch=original;}
});
test('missing hashed chunks stay 404 instead of executing index HTML',async()=>{
 const original=globalThis.fetch;globalThis.fetch=async()=>new Response('<html/>',{status:404,headers:{'Content-Type':'text/html'}});
 try{assert.equal((await proxy.fetch(new Request('https://toothfairy.project-domain.site/chunk-old.js'),env)).status,404);}finally{globalThis.fetch=original;}
});
test('API requests, other hosts and writes are rejected without fetch',async()=>{
 assert.equal((await proxy.fetch(new Request('https://toothfairy.project-domain.site/api/v1/auth/me'),env)).status,404);
 assert.equal((await proxy.fetch(new Request('https://project-domain.site/'),env)).status,404);
 assert.equal((await proxy.fetch(new Request('https://toothfairy.project-domain.site/',{method:'POST'}),env)).status,405);
 await assert.rejects(()=>proxy.fetch(new Request('https://toothfairy.project-domain.site/'),{AZURE_ORIGIN:'http://origin.invalid'}));
});
