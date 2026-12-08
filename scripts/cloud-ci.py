"""Future protected-runner workflow. Plans stay private; no cloud work in Phase 3C.
No bootstrap root, destroy, resource import or DNS operation is supported.
"""
from pathlib import Path
from hashlib import sha256
import argparse,json,os,subprocess
ROOT=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser();parser.add_argument('mode',choices=['plan','apply','init']);args=parser.parse_args()
if os.environ.get('CLOUD_PLAN_ENABLED')!='true':raise SystemExit('Cloud planning is disabled.')
if args.mode=='apply' and (os.environ.get('CLOUD_DEPLOY_ENABLED')!='true' or os.environ.get('GITHUB_REF')!='refs/heads/main'):raise SystemExit('Main-only cloud activation is required.')
private=ROOT/'.cache'/('ci-'+os.environ.get('GITHUB_RUN_ID','local'));private.mkdir(parents=True,exist_ok=True,mode=0o700)
def required(name):
 value=os.environ.get(name)
 if not value:raise SystemExit('Missing protected-runner configuration: '+name)
 return value
def run(argv,env=None,accept=(0,)):
 result=subprocess.run(argv,cwd=ROOT,env=env,capture_output=True)
 if result.returncode not in accept:
  (private/'failure.log').write_bytes(result.stdout+result.stderr)
  raise SystemExit('Protected cloud command failed; inspect private failure.log on the trusted runner.')
 return result.stdout
env=os.environ.copy();env.update({'TF_IN_AUTOMATION':'true','ARM_USE_OIDC':'true','ARM_USE_AZUREAD':'true'})
for source,target in {'ARM_SUBSCRIPTION_ID':'subscription_id','ARM_TENANT_ID':'tenant_id','PROJECT_SUFFIX':'name_suffix','OIDC_SUBJECT_PREFIX':'github_subject_prefix','APPLICATION_OWNER_OBJECT_ID':'application_owner_object_id'}.items():env['TF_VAR_'+target]=required(source)
env['TF_VAR_enable_github_federation']='true'
if os.environ.get('CUSTOM_FRONTEND_ORIGIN'):env['TF_VAR_custom_frontend_origin']=os.environ['CUSTOM_FRONTEND_ORIGIN']
backend={
 'azure':{'resource_group_name':required('AZURE_STATE_RESOURCE_GROUP'),'storage_account_name':required('AZURE_STATE_ACCOUNT'),'container_name':'appstate','key':'application/azure.tfstate','use_azuread_auth':True,'use_oidc':True},
 'aws':{'bucket':required('AWS_STATE_BUCKET'),'key':'application/aws.tfstate','region':'eu-north-1','encrypt':True,'use_lockfile':True}
}
plans={};review=[]
for stack in ['azure','aws']:
 root=ROOT/'infra'/stack
 config=private/(stack+'.backend.hcl');config.write_text('\n'.join(f'{key} = {json.dumps(value)}' for key,value in backend[stack].items()),encoding='utf-8')
 run(['terraform','-chdir='+str(root),'init','-input=false','-lockfile=readonly','-backend-config='+str(config)],env)
 if args.mode=='init':continue
 if stack=='aws':
  azure=json.loads(run(['terraform','-chdir='+str(ROOT/'infra/azure'),'output','-json'],env))
  for name,value in {'aws_account_id':required('AWS_ACCOUNT_ID'),'azure_tenant_id':required('ARM_TENANT_ID'),'entra_api_client_id':azure['api_client_id']['value'],'frontend_origins':json.dumps(azure['frontend_origins']['value']),'runtime_permissions_boundary_arn':required('AWS_RUNTIME_BOUNDARY_ARN'),'enable_certificate':os.environ.get('ENABLE_CERTIFICATE','false'),'activate_custom_domain':os.environ.get('ACTIVATE_CUSTOM_DOMAIN','false'),'custom_api_domain':os.environ.get('CUSTOM_API_DOMAIN') or 'api.toothfairy.project-domain.site'}.items():env['TF_VAR_'+name]=value
 plan=private/(stack+'.tfplan');run(['terraform','-chdir='+str(root),'plan','-input=false','-lock=false','-detailed-exitcode','-out='+str(plan)],env,accept=(0,2))
 document=json.loads(run(['terraform','-chdir='+str(root),'show','-json',str(plan)],env));(private/(stack+'.review.json')).write_text(json.dumps(document,indent=2),encoding='utf-8')
 changes=document.get('resource_changes',[])
 if any('delete' in r['change']['actions'] for r in changes):raise SystemExit('Deletion/replacement requires a separate owner review; this workflow refuses it.')
 if any(r['type'] in ['azurerm_service_plan','azurerm_windows_web_app','azurerm_cosmosdb_account'] for r in changes):raise SystemExit('Prohibited retired architecture detected.')
 if any(r['type'].startswith('azapi_') and (r['type']!='azapi_resource' or r['address']!='azapi_resource.frontend' or r['change'].get('after',{}).get('type')!='Microsoft.Storage/storageAccounts@2025-08-01') for r in changes):raise SystemExit('Only the reviewed keyless frontend ARM resource is permitted.')
 plans[stack]={'resource_changes':changes,'output_changes':document.get('output_changes',{})}
 review += [{'stack':stack,'address':r['address'],'actions':r['change']['actions']} for r in changes if r['change']['actions']!=['no-op']]
if args.mode=='init':raise SystemExit(0)
digest=sha256(json.dumps({'commit':required('GITHUB_SHA'),'plans':plans},sort_keys=True,separators=(',',':')).encode()).hexdigest()
print(json.dumps({'reviewedCommit':required('GITHUB_SHA'),'changeDigest':digest,'changes':review},indent=2))
if args.mode=='apply':
 if required('APPROVED_CHANGE_DIGEST')!=digest or required('APPROVED_COMMIT')!=required('GITHUB_SHA'):raise SystemExit('The private reviewed plan/commit does not match; obtain a fresh review.')
 # Terraform applies exactly these freshly verified saved plans, with locking.
 for stack in ['azure','aws']:run(['terraform','-chdir='+str(ROOT/'infra'/stack),'apply','-input=false',str(private/(stack+'.tfplan'))],env)
 print('Approved application plans applied. Bootstrap and DNS were excluded.')
