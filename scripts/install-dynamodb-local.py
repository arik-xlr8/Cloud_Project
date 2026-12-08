"""Install checksum-pinned DynamoDB Local 3.3.2 under .tools; requires Java 17+."""
from pathlib import Path
from hashlib import sha256
from zipfile import ZipFile
import os, subprocess, urllib.request
root=Path(__file__).resolve().parents[1]
url='https://d1ni2b6xgvw0s0.cloudfront.net/v2.x/dynamodb_local_latest.zip'
expected='667cde09f96f4785cede4d107d8066011e5eeceb5dd4566ea8c74c0d378fe919'
archive=root/'.tools/dynamodb-local.zip';target=root/'.tools/dynamodb-local'
archive.parent.mkdir(exist_ok=True);target.mkdir(exist_ok=True)
if not archive.exists():urllib.request.urlretrieve(url,archive)
if sha256(archive.read_bytes()).hexdigest()!=expected:raise SystemExit('DynamoDB Local checksum changed: review the official release, do not bypass verification.')
with ZipFile(archive) as zip:
    for entry in zip.infolist():
        if not (target/entry.filename).resolve().is_relative_to(target.resolve()):raise SystemExit('Invalid archive path')
    zip.extractall(target)
classpath=os.pathsep.join([str(target/'DynamoDBLocal.jar'),str(target/'DynamoDBLocal_lib/*')])
subprocess.run(['javac','-cp',classpath,'-d',str(target),str(root/'scripts/DynamoLoopback.java')],check=True)
print('Verified DynamoDB Local 3.3.2 installed; loopback-only test launcher compiled.')
