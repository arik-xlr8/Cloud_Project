"""Locally package .NET 10 using AWS Lambda.Tools 7.0.0. NEVER deploys."""
from hashlib import sha256
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED
import json, os, subprocess

ROOT=Path(__file__).resolve().parents[1]
OUTPUT=ROOT/'.cache/lambda'
TOOL=ROOT/'.tools/lambda-tools'/('dotnet-lambda.exe' if os.name=='nt' else 'dotnet-lambda')

def package(name,project):
    if not TOOL.is_file():
        raise SystemExit('Install project-local tool: dotnet tool install Amazon.Lambda.Tools --version 7.0.0 --tool-path .tools/lambda-tools')
    OUTPUT.mkdir(parents=True,exist_ok=True)
    raw=OUTPUT/(name+'.raw.zip');log=OUTPUT/(name+'.build.log')
    with log.open('w',encoding='utf-8') as stream:
        subprocess.run([str(TOOL),'package','--project-location',str(ROOT/project),'--configuration','Release','--framework','net10.0','--function-architecture','x86_64','--output-package',str(raw),'--disable-interactive','true'],cwd=ROOT,stdout=stream,stderr=subprocess.STDOUT,check=True)
    target=OUTPUT/(name+'.zip')
    with ZipFile(raw) as source, ZipFile(target,'w',compression=ZIP_DEFLATED,compresslevel=9) as archive:
        for filename in sorted(source.namelist()):
            if filename.endswith('/') or filename.endswith('.pdb') or filename=='appsettings.Development.json':continue
            if '..' in Path(filename).parts or filename.startswith(('/', '\\')):raise ValueError('Invalid archive path')
            info=ZipInfo(filename,(2000,1,1,0,0,0));info.create_system=3;info.external_attr=0o100644<<16;info.compress_type=ZIP_DEFLATED
            archive.writestr(info,source.read(filename))
    with ZipFile(target) as archive:
        names=archive.namelist();assert 'libSkiaSharp.so' in names
        assert archive.read('libSkiaSharp.so').startswith(b'\x7fELF')
        runtime='CloudProject.Api' if name=='api' else 'ToothFairy.ImageProcessor'
        assert json.loads(archive.read(runtime+'.runtimeconfig.json'))['runtimeOptions']['tfm']=='net10.0'
        assert sum(i.file_size for i in archive.infolist())<250*1024*1024
        assert target.stat().st_size<50*1024*1024
        assert not any('.local/' in x or '.tfstate' in x or x.endswith('.db') for x in names)
    print(f'{name}: .NET 10 Linux x64 ZIP, {target.stat().st_size} bytes; sha256={sha256(target.read_bytes()).hexdigest()}')

if __name__=='__main__':
    package('api',Path('backend/CloudProject.Api'))
    package('processor',Path('backend/ToothFairy.ImageProcessor'))
