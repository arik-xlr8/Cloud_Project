"""Inventory release candidates and ignored runtime files without printing secrets."""
import argparse, collections, json, os, shutil, subprocess, tempfile
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser()
parser.add_argument('--evidence-dir',default='.cache/phase3b/audit',help='Ignored private audit directory; use an ACL-restricted directory when scanning runtime/state files.')
args=parser.parse_args()
EVIDENCE=(ROOT/args.evidence_dir).resolve()
if not EVIDENCE.is_relative_to((ROOT/'.cache').resolve()):
    raise SystemExit('Audit evidence must stay within the ignored workspace cache.')
EVIDENCE.mkdir(parents=True,exist_ok=True)
evidence_prefix=EVIDENCE.relative_to(ROOT).as_posix().rstrip('/')+'/'
def files(*args):
    return [p for p in subprocess.check_output(['git','-c','core.longpaths=true','ls-files','-z',*args],cwd=ROOT).decode('utf-8').split('\0') if p]
tracked=files('--cached')
candidates=sorted(set(tracked+files('--others','--exclude-standard')))
# Audit the original private files, not recursively copied historical scan trees.
# Exclude only tool-generated snapshots; publication scanning stays unfiltered.
generated_snapshot_patterns=['**/ignored-runtime-*/**','**/release-candidate-*/**','**/publication-final-*/**','**/final-publication-*/**']
ignored=files('--others','--ignored','--exclude-standard','--','.',*[f':(top,exclude,glob){pattern}' for pattern in generated_snapshot_patterns])
dangerous=[]
for name in candidates:
    path=Path(name)
    if any(part in {'.local','.cache','.tools','.aws','.azure','.terraform','node_modules','.angular','bin','obj'} for part in path.parts) or path.suffix.lower() in {'.db','.pfx','.key','.pem','.tfstate','.tfplan','.plan'}:
        dangerous.append(name)
# A fresh snapshot prevents removed source files from lingering in a later scan.
snapshot=Path(tempfile.mkdtemp(prefix='release-candidate-',dir=EVIDENCE))
for name in candidates:
    source=ROOT/name
    if source.is_file():
        target=snapshot/name;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(source,target)
runtime=Path(tempfile.mkdtemp(prefix='ignored-runtime-',dir=EVIDENCE))
runtime_count=0
text_extensions={'.key','.pem','.json','.xml','.txt','.log','.md','.hcl','.tfvars','.tfstate','.yaml','.yml','.env'}
for name in ignored:
    path=Path(name)
    if not name.startswith(('.local/','.cache/','frontend/test-results/','infra/')):continue
    if name.startswith(('.cache/nuget/','.cache/npm/','.cache/playwright/','.cache/trivy/','.cache/phase3a/',evidence_prefix)):continue
    source=ROOT/name
    if (path.suffix.lower() not in text_extensions and not name.endswith('.tfstate.backup')) or not source.is_file() or source.stat().st_size>5_000_000:continue
    target=runtime/name;target.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(source,target);runtime_count+=1
config=EVIDENCE/'audit-gitleaks.toml'
config.write_text('title = "Unfiltered private repository audit snapshot"\n[extend]\nuseDefault = true\n',encoding='utf-8')
scanner=ROOT/'.tools/gitleaks'/('gitleaks.exe' if os.name=='nt' else 'gitleaks')
scans={}
for label,directory in [('release',snapshot),('ignored-runtime',runtime)]:
    directory.mkdir(parents=True,exist_ok=True)
    report=EVIDENCE/f'{label}-secrets.json'
    result=subprocess.run([str(scanner),'dir',str(directory),'--redact','--no-banner','--config',str(config),'--report-format','json','--report-path',str(report),'--log-level','error'],capture_output=True)
    findings=json.loads(report.read_text(encoding='utf-8-sig')) if report.exists() else []
    locations=[{'file':str(Path(f['File']).relative_to(directory)) if Path(f['File']).is_absolute() else f['File'],'line':f['StartLine'],'rule':f['RuleID']} for f in findings]
    scans[label]={'exitCode':result.returncode,'findingCount':len(findings),'locations':locations}
has_head=subprocess.run(['git','rev-parse','--verify','--quiet','HEAD'],cwd=ROOT,capture_output=True).returncode==0
summary={
    'evidenceDirectory':EVIDENCE.relative_to(ROOT).as_posix(),
    'trackedFileCount':len(tracked),'candidateFileCount':len(candidates),'ignoredFileCount':len(ignored),
    'ignoredGeneratedSnapshotExclusions':generated_snapshot_patterns,
    'ignoredTopLevelCounts':dict(collections.Counter(p.split('/')[0] for p in ignored)),
    'sensitiveCandidatePaths':dangerous,'runtimeTextFilesScanned':runtime_count,
    'terraformLocksIncluded':sorted(p for p in candidates if p.endswith('.terraform.lock.hcl')),
    'historyExists':has_head,'scans':scans,
}
(EVIDENCE/'repository-audit.json').write_text(json.dumps(summary,indent=2),encoding='utf-8')
print(json.dumps(summary,indent=2))
raise SystemExit(bool(dangerous) or scans['release']['exitCode']!=0 or scans['ignored-runtime']['exitCode'] not in (0,1))
