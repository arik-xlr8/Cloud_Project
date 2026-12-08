"""Read-only public smoke after a future authorized deployment; no synthetic writes."""
from pathlib import Path
import json,os,subprocess,urllib.request,urllib.error
if os.environ.get('CLOUD_DEPLOY_ENABLED')!='true':raise SystemExit('Cloud smoke is disabled until deployment is authorized.')
root=Path(__file__).resolve().parents[1]
def output(stack):return json.loads(subprocess.check_output(['terraform','-chdir='+str(root/'infra'/stack),'output','-json']))
azure=output('azure');aws=output('aws');api=aws['api_origin']['value'];front=os.environ.get('CUSTOM_FRONTEND_ORIGIN') or azure['app_origin']['value']
for url in [front+'/',front+'/runtime-config.js',front+'/auth-bridge.html',api+'/api/health']:
 with urllib.request.urlopen(url,timeout=20) as response:assert response.status==200
try:urllib.request.urlopen(urllib.request.Request(api+'/api/v1/auth/me',headers={'Origin':front,'X-Session-Transport':'bearer'}),timeout=20);raise AssertionError('Anonymous access unexpectedly succeeded')
except urllib.error.HTTPError as error:assert error.code==401
print('Public HTTPS assets, bridge, API liveness and anonymous rejection passed. Authenticated/device acceptance remains separate.')
