"""Check repository Markdown paths; optionally check public HTTPS links with curl."""
import argparse, concurrent.futures, json, re, subprocess
from pathlib import Path
from urllib.parse import unquote, urlsplit

ROOT=Path(__file__).resolve().parents[1]
parser=argparse.ArgumentParser()
parser.add_argument('--external',action='store_true')
args=parser.parse_args()
files=[ROOT/'README.md',ROOT/'AGENTS.md',*(ROOT/'docs').glob('*.md'),*(ROOT/'infra').rglob('README.md'),ROOT/'functions/aws/README.md']
broken=[]; local_count=0; urls=set()
for source in files:
    if not source.exists():continue
    text=source.read_text(encoding='utf-8-sig')
    for destination in re.findall(r'\]\(([^\s)]+)(?:\s+"[^"]*")?\)',text):
        destination=destination.strip('<>')
        if destination.startswith('https://'):
            urls.add(destination);continue
        if destination.startswith(('http://','mailto:','#')):continue
        path=unquote(urlsplit(destination).path)
        if not path:continue
        local_count+=1
        if not (source.parent/path).exists():broken.append({'source':str(source.relative_to(ROOT)),'target':destination})
print(f'Local documentation paths checked: {local_count}; broken: {len(broken)}')
for item in broken:print(json.dumps(item))
if args.external:
    def check(url):
        # Credentials are never used for documentation checks.
        process=subprocess.run(['curl.exe' if __import__('os').name=='nt' else 'curl','-sSL','--head','--max-time','20','--output',__import__('os').devnull,'--write-out','%{http_code}',url],capture_output=True,text=True)
        return {'url':url,'status':process.stdout.strip(),'exitCode':process.returncode}
    with concurrent.futures.ThreadPoolExecutor(max_workers=5) as pool:results=list(pool.map(check,sorted(urls)))
    directory=ROOT/'.cache/phase3a';directory.mkdir(parents=True,exist_ok=True)
    (directory/'documentation-https.json').write_text(json.dumps(results,indent=2),encoding='utf-8')
    failures=[r for r in results if r['exitCode'] or not r['status'].startswith(('2','3'))]
    print(f'Public HTTPS links checked: {len(results)}; non-success: {len(failures)}')
    for result in failures:print(json.dumps(result))
raise SystemExit(bool(broken))
