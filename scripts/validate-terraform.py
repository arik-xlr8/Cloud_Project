"""Validate real provider schemas and MOCK tests in a fresh copy; never open remote state."""
from pathlib import Path
import os, shutil, subprocess, tempfile

ROOT=Path(__file__).resolve().parents[1]
STACKS=('infra/azure','infra/aws','infra/bootstrap/azure','infra/bootstrap/aws','infra/edge')

def main():
    cache=ROOT/'.cache/terraform-validation';cache.mkdir(parents=True,exist_ok=True)
    target=Path(tempfile.mkdtemp(prefix='offline-',dir=cache))
    # Never copy credentials, local variables, backend configuration, state or .terraform metadata.
    for source in (ROOT/'infra').rglob('*'):
        relative=source.relative_to(ROOT)
        if '.terraform' in relative.parts or not source.is_file():continue
        if source.name.endswith(('_override.tf','_override.tf.json')) or source.name in ('override.tf','override.tf.json'):continue
        if source.suffix=='.tf' or source.name.endswith('.tftest.hcl') or source.name=='.terraform.lock.hcl':
            destination=target/relative;destination.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(source,destination)
    for relative in ('.cache/lambda/api.zip','.cache/lambda/processor.zip','functions/edge/static-proxy.mjs'):
        source=ROOT/relative
        if not source.is_file():raise SystemExit(f'Missing local artifact: {relative}; run package-lambda.py first.')
        destination=target/relative;destination.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(source,destination)
    environment={key:value for key,value in os.environ.items() if not key.startswith(('TF_VAR_','TF_CLI_ARGS')) and key!='TF_DATA_DIR'}
    environment['TF_IN_AUTOMATION']='true'
    for stack in STACKS:
        for command in (['init','-backend=false','-input=false','-lockfile=readonly'],['validate'],['test']):
            subprocess.run(['terraform',f'-chdir={target/stack}',*command],env=environment,check=True)
    print('Five isolated roots validated; mock tests only. No remote backend was initialized or contacted.')

if __name__=='__main__':main()
