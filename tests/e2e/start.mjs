import { spawn, spawnSync } from 'node:child_process';
import { mkdirSync, existsSync, watch, writeFileSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..');
const testRoot=path.resolve(process.env.PW_TEST_ROOT);
if(!testRoot.startsWith(path.join(root,'.cache')+path.sep))throw new Error('Test directory must be isolated under .cache');
mkdirSync(testRoot,{recursive:true});
const env={...process.env,ASPNETCORE_ENVIRONMENT:'Development',TOOTH_FAIRY_ROOT:testRoot};
delete env.PW_DOCTOR_PASSWORD;delete env.PW_ADMIN_PASSWORD;
const tool=path.join(root,'tools/ToothFairy.Local/bin/Debug/net10.0/ToothFairy.Local.dll');
function run(args,input,overrides={}){const r=spawnSync('dotnet',args,{cwd:root,env:{...env,...overrides},input,encoding:'utf8',stdio:input?['pipe','pipe','pipe']:'inherit',windowsHide:true});if(r.status!==0)throw new Error('Local test initialization failed; secret input/output withheld.');}
run(['build','tools/ToothFairy.Local','--disable-build-servers','-m:1']);
if(!existsSync(path.join(root,'.local/tls/localhost.pfx')))run([tool,'certificate'],undefined,{TOOTH_FAIRY_ROOT:root});
run([tool,'initialize','--stdin'],JSON.stringify({orthodontistPassword:process.env.PW_DOCTOR_PASSWORD,administratorPassword:process.env.PW_ADMIN_PASSWORD,orthodontistName:'Demo Ortodontist',administratorName:'Demo Yönetici'}));
run([tool,'seed-demo','gözler']);run([tool,'synthetic-image']);
const children=[];
function child(command,args,options={}){const p=spawn(command,args,{cwd:root,env,stdio:'inherit',windowsHide:true,...options});children.push(p);p.on('error',()=>process.exit(1));return p;}
const startApi=()=>child('dotnet',[path.join(root,'backend/CloudProject.Api/bin/Debug/net10.0/CloudProject.Api.dll'),'--urls','https://localhost:5443;http://127.0.0.1:5080'],{cwd:path.join(root,'backend/CloudProject.Api'),env:{...env,Local__DataDirectory:path.join(testRoot,'.local'),ASPNETCORE_Kestrel__Certificates__Default__Path:path.join(root,'.local/tls/localhost.pfx')}});
let api=startApi();let restarting=false;
watch(testRoot,async(_,name)=>{if(name!=='restart-request'||restarting)return;restarting=true;if(process.platform==='win32')spawnSync('taskkill',['/pid',String(api.pid),'/T','/F'],{stdio:'ignore',windowsHide:true});else api.kill('SIGTERM');await new Promise(r=>setTimeout(r,400));api=startApi();for(let i=0;i<100;i++){try{if((await fetch('http://127.0.0.1:5080/api/health')).ok){writeFileSync(path.join(testRoot,'restart-done'),String(Date.now()));break;}}catch{}await new Promise(r=>setTimeout(r,200));}restarting=false;});
for(let i=0;i<100;i++){try{if((await fetch('http://127.0.0.1:5080/api/health')).ok)break;}catch{}await new Promise(r=>setTimeout(r,200));}
child(process.execPath,[path.join(root,'frontend/node_modules/@angular/cli/bin/ng.js'),'serve','--host','127.0.0.1','--ssl','--ssl-cert',path.join(root,'.local/tls/localhost.crt'),'--ssl-key',path.join(root,'.local/tls/localhost.key')],{cwd:path.join(root,'frontend')});
function stop(){for(const p of children){if(p.exitCode!==null||p.killed)continue;if(process.platform==='win32')spawnSync('taskkill',['/pid',String(p.pid),'/T','/F'],{stdio:'ignore',windowsHide:true});else p.kill('SIGTERM');}process.exit(0);}
process.on('SIGTERM',stop);process.on('SIGINT',stop);
await new Promise(()=>{});
