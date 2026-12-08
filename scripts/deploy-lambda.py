"""Future gated artifact deployment. No credentials are printed or persisted."""
from pathlib import Path
import json,os,subprocess
ROOT=Path(__file__).resolve().parents[1]
if os.environ.get('CLOUD_DEPLOY_ENABLED')!='true' or os.environ.get('GITHUB_REF')!='refs/heads/main':raise SystemExit('Cloud deployment is disabled.')
output=json.loads(subprocess.check_output(['terraform','-chdir='+str(ROOT/'infra/aws'),'output','-json']))
for name,function in output['function_names']['value'].items():
 subprocess.run(['aws','lambda','update-function-code','--region','eu-north-1','--function-name',function,'--zip-file','fileb://'+str(ROOT/'.cache/lambda'/f'{name}.zip'),'--publish','--no-cli-pager'],check=True,stdout=subprocess.DEVNULL)
 subprocess.run(['aws','lambda','wait','function-updated-v2','--region','eu-north-1','--function-name',function],check=True)
print('Approved .NET API and image processor artifacts updated.')
