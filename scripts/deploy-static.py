"""Future OIDC/Entra deployment only. Public compiled assets; index uploaded last."""
from pathlib import Path
import html,json,os,shutil,subprocess,tempfile
ROOT=Path(__file__).resolve().parents[1]
if os.environ.get('CLOUD_DEPLOY_ENABLED')!='true' or os.environ.get('GITHUB_REF')!='refs/heads/main':raise SystemExit('Cloud deployment is disabled.')
def output(stack):return json.loads(subprocess.check_output(['terraform','-chdir='+str(ROOT/'infra'/stack),'output','-json']))
azure=output('azure');aws=output('aws');origin=aws['api_origin']['value']
custom=os.environ.get('ACTIVATE_CUSTOM_DOMAIN')=='true' and os.environ.get('CUSTOM_FRONTEND_ORIGIN')=='https://toothfairy.project-domain.site'
config={'apiOrigin':origin,'transport':'cookie' if custom else 'bearer','entra':{'tenantId':azure['entra_tenant_id']['value'],'clientId':azure['spa_client_id']['value'],'audience':azure['api_client_id']['value']}}
if os.environ.get('GA4_MEASUREMENT_ID'):config['analyticsMeasurementId']=os.environ['GA4_MEASUREMENT_ID']
dist=ROOT/'frontend/dist/cloud-project/browser';assert (dist/'index.html').is_file()
for path in dist.rglob('*'):
 if path.is_file() and (path.suffix.lower() in {'.map','.db','.key','.pfx','.pem','.tfstate','.tfplan'} or path.name.startswith('.')):raise SystemExit('Disallowed public asset.')
(dist/'runtime-config.js').write_text('window.__TOOTH_FAIRY__ = '+json.dumps(config,ensure_ascii=True)+';\n',encoding='utf-8')
csp=f"default-src 'self'; base-uri 'self'; object-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob: https://*.s3.eu-north-1.amazonaws.com https://*.google-analytics.com; connect-src 'self' {origin} https://login.microsoftonline.com https://*.s3.eu-north-1.amazonaws.com https://*.google-analytics.com; frame-src 'self'; form-action 'self'; upgrade-insecure-requests"
index=(dist/'index.html').read_text(encoding='utf-8').replace('<head>','<head><meta http-equiv="Content-Security-Policy" content="'+html.escape(csp,quote=True)+'">');(dist/'index.html').write_text(index,encoding='utf-8')
account=azure['storage_account_name']['value'];common=['--account-name',account,'--auth-mode','login','--overwrite','true','--only-show-errors','--output','none']
# Upload without delete: old hashed chunks remain available to already-open tabs.
with tempfile.TemporaryDirectory(prefix='public-assets-',dir=ROOT/'.cache') as temporary:
 staging=Path(temporary)
 for path in dist.rglob('*'):
  if path.is_file() and path.name not in ['index.html','runtime-config.js']:
   target=staging/path.relative_to(dist);target.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(path,target)
 subprocess.run(['az','storage','blob','upload-batch','--destination','$web','--source',str(staging),'--content-cache-control','no-cache',*common],check=True)
for name,content_type in [('runtime-config.js','application/javascript; charset=utf-8'),('index.html','text/html; charset=utf-8')]:
 subprocess.run(['az','storage','blob','upload','--container-name','$web','--name',name,'--file',str(dist/name),'--content-type',content_type,'--content-cache-control','no-store',*common],check=True)
print('Public Azure assets uploaded through Entra; no storage key or SAS used.')
