"""Phase 3C list-price scenario, not billing or a guaranteed spending cap.
Regional prices rechecked Dec 8 2026 against official regional offer/Retail APIs. 7-day activity is 7/30 of the monthly
workload; the separate burst scenario shows all monthly activity in seven days.
"""
import importlib.util,json
from pathlib import Path
spec=importlib.util.spec_from_file_location('state_costs',Path(__file__).with_name('estimate-cloud-costs.py'));old=importlib.util.module_from_spec(spec);spec.loader.exec_module(old)
def estimate(days,burst=False):
 month=days/30;activity=1 if burst else month
 return {
  'Existing Azure and AWS state':sum(old.estimate_partial_state_only(days).values()),
  'Azure Blob public assets (0.1 GB, 1000 writes, 10000 reads)':0.1*0.022*month+(1000*0.05/10000+10000*0.004/10000)*activity,
  'Azure asset internet egress (1 GB)':0.087*activity,
  'Lambda API (10000 calls, 512 MB, 2 seconds)':(10000*0.5*2*0.0000166667+10000*0.20/1000000)*activity,
  'Image Lambda (1000 events, 1 GB, 2 seconds)':(1000*2*0.0000166667+1000*0.20/1000000)*activity,
  'HTTP API (10000 calls)':10000*1.06/1000000*activity,
  'DynamoDB (500000 WRU, 1M RRU, 1 GB)':(500000*0.67/1000000+1000000*0.1345/1000000)*activity+0.269*month,
  'S3 (1 GB, 10000 writes, 20000 reads)':0.023*month+(10000*0.005/1000+20000*0.0004/1000)*activity,
  'Secrets Manager (one secret, 1000 reads)':0.40*month+1000*0.05/10000*activity,
  'SSM Standard SecureString and standard throughput':0,
  'KMS request reserve (no customer-managed key)':10000*0.03/10000*activity,
  'CloudWatch Logs (0.1 GB)':0.1*0.54*activity+0.1*0.028*month,
  'AWS application internet egress (1 GB)':0.09*activity,
  'ACM integrated certificate and HTTP API custom domain':0,
  'Existing domain, DNS, optional Workers Free':0,
  'Public standard Actions / owner-operated trusted runner':0,
 }
if __name__=='__main__':
 for days,burst in [(7,False),(30,False),(7,True)]:
  costs=estimate(days,burst);print(json.dumps({'days':days,'all_monthly_activity_in_seven_days':burst,'costsUsd':{k:round(v,6) for k,v in costs.items()},'grossUsd':round(sum(costs.values()),6),'reserveUsd':0.20,'withReserveUsd':round(sum(costs.values())+0.20,6)},indent=2))
