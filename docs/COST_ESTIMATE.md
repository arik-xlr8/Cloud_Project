# Cost estimates and observations — December 9, 2026

## Owner-supplied actual screenshots

The final [README cost evidence](../README.md#cost-estimate-and-actual-cost-evidence) embeds sanitized originals supplied on December 9. Azure displays **actual cost < USD 0.01** for December 2026, a **USD 6.08 forecast** and the existing **USD 5/month budget**. The forecast is not a charge and exceeds both the budget and the workload model; continued monitoring is needed.

AWS displays **USD 0.04 total** for the selected **December 1, 2025–December 9, 2026** range, with monthly granularity and one applied filter. This is not a project-only attribution or a paid invoice. The screenshot does not separately show gross/credit/net components. Its newer amount does not replace or retroactively change the different-scope API observations below.

Both images retain their original costs, dates and labels. Only sensitive identity/browser fields have opaque masks; every unmasked pixel was checked against the preserved local original. Model inputs were last validated December 8; rerunning the model on December 9 reproduced USD 0.614257/7 days and USD 1.930470/30 days including reserve. No new price lookup or settled billing confirmation is implied.


## Earlier read-only API observation

December 8, 2026, **02:55:27 UTC / 05:55:27 Istanbul**: Azure project December-MTD ActualCost is **USD 0.0001841 pretax** (posted state usage); AWS account usage **USD 0.0002724**, credit **USD -0.0002724**, available estimated net **USD 0**. No settled invoice or out-of-pocket payment is verified. Both USD 5 alerts and AWS Free Plan ACTIVE are unchanged. Earlier observations below are historical snapshots; use the latest [README cost evidence](../README.md#cost-estimate-and-actual-cost-evidence) for submission.

## Phase 6 actual available observations — December 8, 2026

At **02:22:31 UTC**, Azure Cost Management `ActualCost`/December month-to-date grouped by resource group returned **USD 0.0001345 pretax** for the project state RG; the frontend RG had no posted row. This is accrued provider data, not a claim of free hosting or a settled invoice. Credits and out-of-pocket payment were not independently determined.

AWS Cost Explorer queried Dec 1 inclusive–Dec 9 exclusive, daily `UnblendedCost`, grouped by `RECORD_TYPE` and `SERVICE`: usage **USD 0.0002724** (S3 0.0002424, Secrets Manager 0.0000300), credits **USD -0.0002724**, available net **USD 0**. All eight days have `Estimated=true`; results are account-level and may exclude very recent verification traffic. They are not project-exclusive allocation or proof of zero cash expenditure. Free Plan remains ACTIVE, credit remaining **USD 159.999728**, expiry June 6, 2027; no upgrade was made.

Both existing monthly USD 5 budgets remain configured (Azure four notifications; AWS three). Their displayed monthly actuals were still zero at the earlier budget read; billing/budget timing and rounding differ. Azure's separate annual USD 25 budget shows historical account actual **USD 3.6459202045647405**, which is not the project's spend. Notification delivery and settled invoices were not tested. Budgets are alerts, not spending caps.

The gross model below remains unchanged; available credits do not remove usage charges from the estimate. The final README now includes the owner-supplied screenshots described above; these earlier API figures remain historical. [public verification summary](../README.md#verification-and-evidence), [public verification summary](../README.md#verification-and-evidence). Private raw cost responses stay outside Git.

API definitions: [Azure Cost Management Query](https://learn.microsoft.com/en-us/rest/api/cost-management/query/usage?view=rest-cost-management-2025-03-01), [AWS GetCostAndUsage](https://docs.aws.amazon.com/aws-cost-management/latest/APIReference/API_GetCostAndUsage.html).

## Phase 5 delivery additions

OIDC federation, scoped IAM/Entra identities and GA4 Standard add no new paid hosting SKU. The public repository uses standard hosted quality runners and a disposable owner-hosted cloud runner; no paid runner or always-on VM was provisioned. Existing storage, request and deployment operations remain metered and covered only by the limited verification reserve. The modeled totals remain **USD 0.614257 / 7 days** and **USD 1.930470 / 30 days**, subject to the workload and burst limits below; these are not measured invoices. Sources checked December 8: [GitHub Actions billing](https://docs.github.com/en/actions/concepts/billing-and-usage), [AWS IAM/STS pricing](https://docs.aws.amazon.com/IAM/latest/UserGuide/introduction.html), [Google Analytics Standard](https://marketingplatform.google.com/about/analytics/).

All figures are modeled gross USD before tax, promotional credits and free usage offsets. They are not invoices. Phase 4A provisioned the approved metered serverless/storage infrastructure; the gross model remains unchanged after live price revalidation. The prior USD 1.26 proposal is superseded by dedicated Azure Blob hosting, actual transaction/index/authentication overhead and explicit egress assumptions.

Run `python scripts/estimate-serverless-costs.py` to reproduce the model. The existing approval envelope stays **USD 1 per 7 days / USD 2 per 30 days**; USD 5 budget alerts are unchanged and are not a hard spending cap.

| Component | 7 days, proportional traffic | 30 days |
| --- | ---: | ---: |
| Existing Azure/AWS state | 0.014720 | 0.018170 |
| Azure static storage and requests | 0.002613 | 0.011200 |
| Azure public-asset egress | 0.020300 | 0.087000 |
| API Lambda | 0.039356 | 0.168667 |
| Image Lambda | 0.007824 | 0.033533 |
| HTTP API | 0.002473 | 0.010600 |
| DynamoDB | 0.172317 | 0.738500 |
| Private S3 | 0.018900 | 0.081000 |
| Secrets Manager | 0.094500 | 0.405000 |
| Standard SSM parameters | 0 | 0 |
| KMS request reserve | 0.007000 | 0.030000 |
| CloudWatch logs | 0.013253 | 0.056800 |
| AWS application egress | 0.021000 | 0.090000 |
| Optional Workers Free, integrated ACM, existing-domain DNS | 0 | 0 |
| **Gross** | **0.414257** | **1.730470** |
| Additional per-period reserve | 0.200000 | 0.200000 |
| **Total with reserve** | **0.614257** | **1.930470** |

## Workload and price assumptions

Monthly: 10,000 API invocations at 512 MB/2 seconds, 1,000 image events at 1 GB/2 seconds; 500,000 DynamoDB write request units and 1 million read units including transaction/index/lease/auth overhead; 1 GB retained DynamoDB data; 1 GB total versioned S3 data with 10,000 writes and 20,000 reads; 0.1 GB public Azure assets with 1,000 writes/10,000 reads; 1 GB egress from each cloud; 0.1 GB logs; one managed secret and 1,000 reads; 10,000 KMS requests as a reserve.

North Europe Azure Hot LRS inputs: storage 0.022/GB-month, writes 0.05/10,000, reads 0.004/10,000, modeled egress 0.087/GB. Stockholm inputs: DynamoDB 0.67/million WRU, 0.1345/million RRU and 0.269/GB-month; Lambda 0.0000166667/GB-second plus 0.20/million requests; HTTP API 1.06/million requests; S3 0.023/GB-month, PUT 0.005/1,000 and GET 0.0004/1,000; logs 0.54/GB ingested and 0.028/GB-month; internet egress reserve 0.09/GB. These inputs were refreshed before Phase 4A allocation from official AWS eu-north-1 regional offer files and the Azure Retail Prices API for North Europe. The fresh Lambda/DynamoDB/API/S3/logs/secret/KMS/storage/egress prices match the model; raw snapshots are retained privately.

Secrets Manager is 0.40/secret-month plus 0.05/10,000 requests. Standard SSM at standard throughput has no storage/request fee; AWS-managed encryption adds no customer-managed-key monthly fee. KMS request allowance is conservatively not subtracted. There is no provisioned concurrency, VPC/NAT, load balancer, Front Door, paid CDN, customer-managed KMS key, DynamoDB PITR or paid Worker.

Normal seven-day activity scales monthly traffic by 7/30, while storage/secret occupancy is prorated and state-operation assumptions stay conservative. **If all monthly traffic occurs in seven days**, the result becomes **1.192654 gross / 1.392654 with reserve**, exceeding the USD 1 weekly envelope. That burst is not approved by this estimate. Limit the synthetic demo workload or obtain a new explicit cost decision; do not hide the difference in a monthly average.

A 1 GB retained-data assumption includes version/history growth. Five-minute session renewal creates durable records, and transaction markers are retained. Cold starts, retries, image complexity, longer API durations, extra users, unbounded internet traffic or retained versions can exceed the model. Gateway/DynamoDB throughput controls and budgets do not guarantee a monetary ceiling. The monthly margin is only about USD 0.07 after reserve.

## Free offers, DNS and current footprint

Do not assume per-service Free Tier eligibility solely from CLI authentication or Free Plan status. Prior and final read-only account evidence must be considered separately from gross estimates. Eligible AWS charges may use promotional credit; no automatic plan upgrade is permitted. Azure credits are not assumed. Existing budgets, notification settings and state infrastructure are preserved.

The root domain already exists; no purchase is needed. Renewal is an existing owner expense, excluded from incremental project cost. DNS-only API with an integrated ACM certificate has no extra certificate/domain mapping fee. Optional Workers Free has a 100,000/day request and 10 ms CPU boundary; never upgrade to its paid plan. Hostinger alone cannot change the authoritative Cloudflare zone. Trusted owner-operated runner hardware/network cost is not priced as a new cloud service; no paid runner is approved.

State-only model remains about 0.014720/7 days and 0.018170/30 days before credits. Billing observations and source snapshots are in [public verification summary](../README.md#verification-and-evidence); zero monthly displayed cost does not establish a settled invoice.

Sources: [Azure storage pricing](https://azure.microsoft.com/en-us/pricing/details/storage/blobs/), [DynamoDB pricing](https://aws.amazon.com/dynamodb/pricing/), [Lambda](https://aws.amazon.com/lambda/pricing/), [HTTP API](https://aws.amazon.com/api-gateway/pricing/), [S3](https://aws.amazon.com/s3/pricing/), [Secrets Manager](https://aws.amazon.com/secrets-manager/pricing/), [Systems Manager](https://aws.amazon.com/systems-manager/pricing/), [KMS](https://aws.amazon.com/kms/pricing/), [Workers Free](https://developers.cloudflare.com/workers/platform/pricing/).

## Actual Phase 4A observations

Thirty-six new Terraform objects were created, making 50 with the preserved baseline. Additionally the service created `AWSServiceRoleForAPIGateway` and API startup created one Standard SecureString; neither introduces a new recurring service category. No F1, Cosmos, VM, NAT, paid hosting/CDN, CMK, PITR, provisioned concurrency, ACM or Worker was added. AzAPI changes management software, not the Azure SKU or price.

Both monthly budget actuals still show 0; Azure's annual budget shows 3.6457857 USD of account spending without project attribution. AWS Cost Explorer returns no service rows for December 1–8 and marks every day estimated. No settled zero-cost invoice is claimed. One billing read plus minimal synthetic verification is covered by the existing 0.20 reserve; avoid repeated billing/traffic probes.

AWS Free Plan remains FREE ACTIVE. Credit readings rose from 120 to 140 and finally **160 USD**; completed Lambda and DynamoDB activities each show a 20 USD reward. Expiry is June 6, 2027 13:00:59 UTC. Credit does not alter the gross approval envelope or guarantee zero out-of-pocket cost. The remaining monthly modeled margin is still only about 0.07 USD.

At the Phase 4A boundary the table/objects were empty, HMAC had no value and frontend workload was not published. Those are historical observations, superseded by the Phase 4B results below. The full modeled monthly workload remains a forecast, not observed consumption.

## Phase 4B measured sample

The authorized initial Angular publication contains 26 files / 897,809 bytes. Administrator/HMAC initialization is complete. A bounded live verification created two synthetic Orthodontist accounts (both subsequently disabled), one patient and one attachment; the retained S3 original/thumbnail total is 1,306 bytes. No new infrastructure or recurring service category was introduced.

For December 7, 23:18–23:27 UTC (December 8 local), CloudWatch reported 70 API invocations with 15,066 ms total billed duration at 512 MB, one processor invocation with 1,781 ms billed at 1 GB, and DynamoDB 741 read / 879 write capacity units. Applying the existing model gives roughly USD 0.00093 for these Lambda/API/DynamoDB variable components. This is a partial estimate: ingestion can lag and it excludes Azure operations/egress, S3, secret/SSM/KMS, logs and inspection calls. It is not a bill or a new free-tier claim. The existing USD 0.20 reserve covers limited verification activity; the gross 7/30-day approval model is unchanged. See [public verification summary](../README.md#verification-and-evidence).
