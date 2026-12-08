# Tooth Fairy

Tooth Fairy is a Turkish orthodontic practice management application built for a university multi-cloud computing project. Orthodontists manage patients, manual warning histories, appointments, appointment-linked procedures, an interactive FDI odontogram, supervisor-review tracking, same-day reminders and private clinical images. Administrators manage application accounts without access to clinical workspaces. The interface supports mobile routed forms and light/dark themes.

**Live application:** [Tooth Fairy on Azure](https://tfweb720a0b85.z16.web.core.windows.net)

**API health:** [AWS Stockholm endpoint](https://b92jhrmo4d.execute-api.eu-north-1.amazonaws.com/api/health)

**Source:** [arik-xlr8/Cloud_Project](https://github.com/arik-xlr8/Cloud_Project)

The eleven required technical components have working evidence. **Academic submission is pending** the owner-provided billing screenshots, final video/link and attribution review. Physical Safari and human accessibility acceptance are not certified. This is a synthetic-data academic demonstration, not a production clinical service. Credentials and real patient records are not published.

## Architecture

```mermaid
flowchart LR
  U[Browser: Angular] -->|HTTPS static assets| AZ[Azure Blob static website]
  U -->|PKCE sign-in popup| E[Microsoft Entra ID]
  U -->|HTTPS API and temporary memory bearer| GW[AWS HTTP API: Stockholm]
  GW --> API[.NET 10 API Lambda]
  API --> DB[DynamoDB]
  API --> SM[Secrets Manager: upload intent HMAC]
  API --> DP[SSM SecureString: Data Protection keys]
  U -->|Authorized signed POST| IN[Private S3 incoming prefix]
  IN -->|ObjectCreated| L[.NET image processor Lambda]
  L --> SM
  L --> DB
  L --> OUT[Private S3 original and thumbnail]
  U -->|Owner-authorized short-lived signed GET| OUT
  U -.->|Explicit consent: generic app_action| GA[GA4]
  GH[GitHub Actions] -.->|Separate temporary OIDC identities| AZ
  GH -.->|Separate temporary OIDC identities| API
```

| Provider | Responsibility and reason |
| --- | --- |
| Azure North Europe | Hosts the actual Angular static frontend; Blob storage avoids an always-on web server. Entra supplies Microsoft user authentication. Separate private Blob containers hold Azure Terraform state |
| AWS eu-north-1, Stockholm | HTTP API and .NET 10 Lambda backend, DynamoDB, private S3, S3-triggered image Lambda, Secrets Manager, SSM and CloudWatch; metered serverless services suit a small demonstration |
| Google Analytics | Direct GA4 custom-event integration; Google Tag Manager is not required |
| GitHub Actions | PR quality/plan checks and protected deployment of an approved main commit using OIDC |

The **browser is the communication boundary**: it downloads real application code from Azure and uses that code to call AWS over HTTPS. AWS validates authentication and ownership, persists records and authorizes direct private S3 transfers. S3 events invoke a separate processor; an HTTP-only function is not used to claim the event-trigger requirement. Both providers host real functional components. Provider-assigned HTTPS addresses work without custom DNS, a VM, NAT gateway or Kubernetes.

## Authentication, data and privacy

- Local application credentials and Microsoft Entra sign-in map to the same internal account through explicit linking. The backend validates the Entra access-token signature, issuer, audience and scope **plus the bound application session**, active status, role and workspace owner. Matching an email address does not create or link an account. The linking form asks for the **Tooth Fairy password**; a Microsoft password belongs only in Microsoft's popup.
- Provider-hosted cross-origin operation uses short-lived **in-memory** bearer tokens with rotation/revocation and a seven-day absolute session boundary. Tokens are not saved in local/session storage. A fresh page may require sign-in. Local development retains secure cookie authentication and CSRF controls. CORS permits only configured origins.
- [DynamoDB storage](backend/CloudProject.Api/Storage/DynamoDocumentStore.cs) provides persistent owner-scoped records, concurrency guards, optimistic ETags and idempotency. A real new-session read retained the synthetic patient; a concurrent appointment test produced one success and one conflict. Local development uses SQLite and is not automatically migrated to the cloud.
- [Image processing](backend/CloudProject.Api/Storage/CloudAttachments.cs) uses constrained S3 POSTs, signed upload intents, version-bound results and tombstones. Actual `ObjectCreated` notifications produce private thumbnails. The image bucket has public access blocks, encryption and versioning; direct anonymous access is denied. An already-issued signed read can remain usable for its documented maximum 60 seconds.
- Secrets Manager holds the upload-intent HMAC; SSM SecureString holds runtime Data Protection keys. Terraform manages configuration/permissions, not secret values or passwords. Existing initialization is complete and must not be repeated.
- [GA4 integration](frontend/src/app/shared/analytics.service.ts) uses `G-31NKR4WPM3`, explicit consent, disabled automatic page views, denied advertising personalization and allowlisted `app_action` / `action=dashboard_opened`. The owner confirmed Enhanced Measurement and automatic measurements are OFF. The inspected payload excludes patient/clinical data, usernames, application user IDs, sensitive URLs and tokens. Shared aggregate identifiers make GA4 active-user/session counts unsuitable as individual-user metrics. Google still receives ordinary network/browser metadata.

## Verification and evidence

The deployed application commit is `4b12440cb976e57271f675d68647a73af715df3d`. The later main documentation baseline is `3efc29eb47e822086c45ce64aa51767d263fa885`. All 27 deployed assets matched the approved release. Phase reports, raw logs, presentation scripts, state and plans are owner-only material and are deliberately excluded from this publication.

| # | Mandatory requirement | Actual evidence and implementation |
| --- | --- | --- |
| 1 | Functional multi-cloud communication | Azure-hosted browser performed authenticated AWS API calls and private S3 uploads; [API client](frontend/src/app/shared/api.service.ts), [Azure IaC](infra/azure/main.tf), [AWS IaC](infra/aws/main.tf) |
| 2 | Working browser frontend | Published login and clinical profile observed; 27 asset hashes matched; current browser regression covers routed forms, calendar, odontogram, themes and navigation; [routes](frontend/src/app/routes.ts) |
| 3 | Real backend | Live `/api/health` 200 and anonymous clinical 401/no-store; role 403 and foreign-owner 404; [.NET API](backend/CloudProject.Api/Program.cs) |
| 4 | Persistent database | Actual DynamoDB patient read after logout/new login, independent metadata query and concurrent appointment 201/409; [store](backend/CloudProject.Api/Storage/DynamoDocumentStore.cs) |
| 5 | Event-triggered serverless function | Real S3 POST 204 → ObjectCreated → ready thumbnail; three processor REPORT records during initial, duplicate and late uploads; [processor](backend/ToothFairy.ImageProcessor), [notification](infra/aws/main.tf) |
| 6 | Private object storage | Authorized thumbnail 200, unsigned 403, other-owner 404; private bucket policies/encryption/versioning inspected; [object adapter](backend/CloudProject.Api/Storage/CloudObjects.cs) |
| 7 | Managed secrets | Working HMAC-intent validation and managed-key cursor round trip; HMAC metadata unchanged without retrieving its value; [AWS configuration](infra/aws/main.tf) |
| 8 | Entra sign-in and backend token validation | Owner completed real Microsoft linking/sign-in; 14 live Entra checks passed, including bound session/renewal/logout; [validator](backend/CloudProject.Api/Auth/EntraTokenValidator.cs), [sessions](backend/CloudProject.Api/Auth/ServerlessSessions.cs) |
| 9 | GA4 custom event | Google request at **2026-12-08 01:34:17 UTC** returned **204**; owner confirmed Realtime `app_action` with `action=dashboard_opened`. Automatic settings confirmed OFF. [Event implementation](frontend/src/analytics.ts). Owner screenshot is pending |
| 10 | Terraform and remote state | Four preserved remote states, 86 existing resource identities and four zero-change full plans; five roots validate and 17 infrastructure tests pass; [roots](infra), state table below |
| 11 | PR/main CI/CD with OIDC | Actual protected Azure/AWS plan/apply/publish identities; successful PR plan and approved main deployment linked below; [workflows](.github/workflows) |

Successful public workflow evidence:

- [Implementation PR #1](https://github.com/arik-xlr8/Cloud_Project/pull/1), [PR quality](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47959618710), [PR OIDC Terraform plan](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47959618716).
- [Exact main release quality](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47960644570), [reviewed main plan](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47960647659), [protected main deployment](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47961471682).
- [Post-deployment zero-change plan](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47963202002), [latest documentation-baseline quality](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47966130809).

A focused December 8 live follow-up passed **16/16 checks**: exact list/filter restoration with browser back, forward, a mobile routed editor, light/dark themes and no analytics without consent. The previous inconclusive check was a query-string-sensitive test expectation, not an application defect. Its one new synthetic account was deactivated; mobile viewport emulation does not certify physical Safari.

The complete December 8 regression passed **284 tests: 188 backend + 56 frontend + 20 browser + 17 Terraform + 3 optional Worker**, plus **30 native Windows console cases** for Turkish usernames. These are not counts of physical devices or independent academic criteria. Current-source/publication and full-history secret scans passed. The private working directory contains credentials/state and is not claimed secret-free. npm/NuGet reported no known vulnerabilities; 15 IaC scanner findings remain documented cost/design exceptions, including no dedicated CMKs/PITR/tracing. Zero findings from one scanner would not establish production security.

## Local development

Windows development uses project-local Node, .NET and Terraform. See [toolchain](docs/TOOLCHAIN.md). From the repository root:

```powershell
# First machine setup; installs project-local tools/dependencies.
./scripts/Install-LocalTools.ps1
. ./scripts/Use-LocalTools.ps1
./scripts/Install-Dependencies.ps1

# Only for an empty local account store; never resets existing users.
./scripts/Initialize-LocalAccounts.ps1
./scripts/Start-Local.ps1
# Later:
./scripts/Stop-Local.ps1
```

Open **https://localhost:4200**. The local self-signed certificate needs a localhost browser exception; no system trust modification is required. Angular proxies HTTPS API localhost:5443; the process health URL is `http://127.0.0.1:5080/api/health`. Local databases, images, TLS/Data Protection keys and account settings live in ignored `.local/` directories. Passwords are entered through masked interactive prompts and never supplied in this README.

For full local verification, stop manual local servers before `./scripts/Validate.ps1`. DynamoDB Local needs Java 17+ and `python scripts/install-dynamodb-local.py`; Lambda packaging uses `Amazon.Lambda.Tools` 7.0.0 installed into `.tools/lambda-tools`. The validation script uses synthetic data and isolated Terraform test copies. For a narrow change, run only relevant tests; do not rerun unrelated suites to generate a larger count.

## Terraform deployment and remote state

Existing resources and accounts are already initialized. **Do not re-bootstrap, recreate the administrator/HMAC, or replace state.** Application and bootstrap roots are separate:

| Root | Backend / state key | Managed scope |
| --- | --- | --- |
| `infra/bootstrap/azure` | Private Azure Blob, `tfstate` container, `bootstrap/azure.tfstate` | State storage and related access; 9 managed objects |
| `infra/azure` | Private Azure Blob, `appstate` container, `application/azure.tfstate` | Frontend/Entra/OIDC application configuration; 27 objects |
| `infra/bootstrap/aws` | Private S3, `bootstrap/aws.tfstate` | State bucket, OIDC/CI identity boundaries; 23 objects |
| `infra/aws` | Private S3, `application/aws.tfstate` | API, database, image processing/storage and runtime permissions; 27 objects |

Azure state uses Entra and Blob lease locking, public access disabled and a restricted network boundary. AWS state uses temporary credentials, versioning, encryption and native S3 lockfiles. State and raw plans remain private. The optional `infra/edge` root is validated but not deployed; it is not one of the four active remote states.

For an **authorized operator** validating the existing environment, authenticate through `az login` and `aws login --region eu-north-1`, select the approved subscription/profile, and prepare ignored backend/variable files from the root-specific `.example` files. Never copy a state file or credentials into source. Test Terraform provider compatibility with `scripts/Test-TerraformAuthentication.ps1`; native temporary browser credentials are preferred, with a supported temporary `credential_process` fallback only if needed. Do not create permanent access keys.

```powershell
. ./scripts/Use-LocalTools.ps1
./scripts/Test-TerraformAuthentication.ps1 -EvidenceDirectory .cache/operator-auth
python scripts/package-lambda.py
terraform -chdir=infra/azure init -input=false -backend-config=azure.backend.hcl
terraform -chdir=infra/aws init -input=false -backend-config=aws.backend.hcl
terraform -chdir=infra/azure validate
terraform -chdir=infra/aws validate
# Read-only metadata plans; run privately, never during recording:
terraform -chdir=infra/azure plan -input=false -lock=false
terraform -chdir=infra/aws plan -input=false -lock=false
```

Use the already configured backends, not `-migrate-state`, for this environment. Read-only plan identities cannot acquire a write lease, hence `-lock=false` for inspection; **apply uses normal locking**. Newly rebuilt ZIP hashes can produce expected code changes even when runtime behavior is unchanged. Inspect them rather than ignoring `source_code_hash` or treating them as proven infrastructure drift.

For an actual release, use the protected process below. Initial provisioning and changes to bootstrap/federation require a separately reviewed privileged owner operation; routine CI cannot grant itself broader permissions. [Detailed state runbook](docs/TERRAFORM_BOOTSTRAP_GUIDE.md), [CI/CD design](docs/CI_CD_PLAN.md).

## GitHub Actions OIDC delivery

1. A reviewed same-repository pull request runs `ci.yml` and `cloud-plan.yml`. Fork code is excluded from cloud credentials. Main requires `quality` and `plan` with strict protection, including administrators.
2. Start a fresh, isolated one-job Linux runner labelled `tooth-fairy-trusted` for an approved cloud job. Existing state firewall rules remain intact. Allow only the reviewed PR's exact `refs/pull/<number>/merge` environment branch rule; approve the `terraform-plan` environment. No permanently running runner is required.
3. Review the private Azure/AWS resource changes and exact commit/digest. Raw state and plans must not be public artifacts, comments or video content. Do not merge without owner approval.
4. After merge and successful quality on the exact main commit, obtain its reviewed main plan. Dispatch **Approved main cloud release** with `activate=true`, `approved_commit=<exact main SHA>` and `approved_change_digest=<reviewed digest>`; approve `production-infrastructure` and `production-deployment` gates. **This is an explicitly dispatched, reviewed main release, not an automatic deploy on every push.**
5. Separate temporary Azure/AWS plan, apply and publisher identities are used. Exact repository/environment subjects and audiences constrain OIDC. The apply job rejects deletion/replacement and requires matching commit/digest before applying saved plans with locking. Publisher uploads the two Lambda packages and Azure assets, index last, then performs public smoke checks. Existing hashed chunks remain available.
6. Recheck the deployed version and read-only drift; remove the disposable runner after evidence is retained. No permanent AWS access keys, Azure deployment secret or storage key belongs in Actions.

Actual main release evidence is linked above. Single-owner environment self-review is enabled; independent two-person approval is not claimed. No formal GitHub Release/tag currently exists. Documentation preparation does not automatically authorize a cloud deployment.

## Cost estimate and actual cost evidence

The course cap is **USD 30 total**; owner operating targets are USD 1/7 days and USD 2/30 days. Both existing monthly USD 5 budget alerts are preserved; alerts do not stop expenditure. No paid hosting upgrade was made.

The reproducible proportional-workload model (`python scripts/estimate-serverless-costs.py`) is **USD 0.614257/7 days** and **USD 1.930470/30 days**, including a USD 0.20 reserve per period, before tax/credits/free offsets. A concentrated weekly burst model reaches **USD 1.392654**, above the owner's weekly target. [Detailed assumptions](docs/COST_ESTIMATE.md).

Latest read-only observation: **December 8, 2026, 02:55:27 UTC / 05:55:27 Istanbul**.

| Scope / metric | Resource usage before credit | Promotional credit | Available net / actual billing |
| --- | ---: | ---: | --- |
| Azure project resource groups, December MTD `ActualCost` | **USD 0.0001841**, pretax remote-state usage | Not independently determined | No settled invoice or cash payment verified; frontend RG has no posted row yet |
| AWS account, Dec 1 inclusive–Dec 9 exclusive, daily `UnblendedCost` | **USD 0.0002724** | **USD −0.0002724** | **USD 0 estimated net**, not a settled zero-cost invoice |

AWS rows are S3 USD 0.0002424 and Secrets Manager USD 0.0000300; all eight returned days are estimated. The observation is account-level, not a project-exclusive allocation, and recent calls can appear later. AWS Free Plan is ACTIVE with USD 159.999728 remaining credit. Azure's annual-budget historical account actual USD 3.6459202045647405 is not attributed to this project. Absence of a posted service row does not prove free service. [Azure cost query definition](https://learn.microsoft.com/en-us/rest/api/cost-management/query/usage?view=rest-cost-management-2025-03-01), [AWS cost query definition](https://docs.aws.amazon.com/aws-cost-management/latest/APIReference/API_GetCostAndUsage.html).

**Pending owner-provided evidence:** genuine Azure actual-cost and AWS usage/credit/net screenshots, plus budget views. No screenshots are embedded or claimed yet. Capture the following with account IDs, email and unrelated billing data hidden:

- **Azure portal → Cost Management → Cost analysis:** approved subscription, December 2026 MTD, actual cost/USD, filter application and state resource groups, group by resource group/service. Also capture the existing USD 5 monthly budget/notifications. UI rounding may show USD 0.00; retain the exact API figures above as supplemental evidence.
- **AWS Billing and Cost Management → Cost Explorer:** Dec 1–8, Daily, Unblended cost, group by Service. Capture Usage separately from Credit/Refund and the net view, keeping the estimated/date labels visible. Capture Free Plan credit status and **Budgets → existing USD 5 budget**. Remaining credit is not expenditure.

## Individual contribution

Single developer/project owner: **[arik-xlr8](https://github.com/arik-xlr8)**. The owner selected and approved the product/cloud architecture, controlled account enrollment/budgets, privately initialized accounts/secrets, performed real Microsoft and GA4 dashboard checks, and approved delivery gates. Implementation, tests, Terraform/workflows and documentation were developed with Codex assistance under owner direction; generated work requires owner review under the course's attribution policy. No additional team member is claimed. **Academic identity/student details and final contribution wording await owner confirmation.**

## Justified manual and runtime exceptions

| Item | Why it is outside ordinary application Terraform |
| --- | --- |
| Existing account enrollment and USD 5 budgets | Owner created them before provisioning as required by the course; preserved rather than duplicated or adopted destructively |
| GA4 property/stream and measurement switches | Owner-managed analytics console configuration; independently confirmed settings/actual ingestion; application integration is versioned |
| Initial HMAC/admin values | Secure interactive initialization keeps passwords/HMAC values out of source, Terraform state and CI; resources/permissions are Terraform-managed |
| SSM Data Protection key material | Created by the framework at runtime under a narrow Terraform-managed permission prefix; dynamic encrypted key value is not a Terraform input |
| API Gateway service-linked role | AWS creates the service role automatically; it is account-scoped and not an app-owned arbitrary role to delete |
| Existing GitHub repository/settings/review gates and disposable runner | Platform bootstrap configured through authenticated management, not an application-cloud resource; workflow and cloud trust definitions are versioned. A human review intentionally remains |
| Microsoft account linking/consent | Each user deliberately proves their app identity and selects Microsoft identity; not an IaC-created user credential |
| Custom DNS | Not used. Provider HTTPS satisfies the active deployment. Existing domain/root/email/records remain untouched |

## Known limitations

Physical iPhone Safari and screen-reader/actual 200% zoom acceptance remain incomplete; the owner reported a positive phone experience without completing the detailed checklist. Browser emulation is separate evidence. Optional advanced cloud fault-injection, forced cross-instance key recovery, all Entra reset/race permutations, adversarial-fork and live rollback demonstrations remain unverified; they are not newly discovered defects or missing course components.

The data model/owner-partition serialization targets a small academic workload. No PITR, dedicated customer-managed keys or full production operational assurance is claimed. No real clinical data, medical analysis, patient/supervisor portal, outbound SMS/email or closed-app notification guarantee is supported. Quota tracking remains removed. Formal final acceptance requires owner review of the remaining device/accessibility checks and deliverables.

## Cleanup after grading approval

**Do not destroy or disable this live application during delivery preparation.** Obtain separate explicit approval after recording and confirming grading availability/retention requirements. Inventory exact project resources and delayed costs; preserve budgets and unrelated resources. Securely back up all four authoritative states and required data/key recovery material. Review application destroy plans while state backends remain available; any deletion protection removal, S3 version/delete-marker purge and runtime SSM key deletion needs explicit review. Keep `force_destroy=false` and honor the Secrets Manager recovery window. Remove app resources before migrating/reviewing bootstrap teardown; preserve evidence and verify residual resources/costs afterward. No account-wide sweep, forced unlock or empty-state replacement. [Ordered cleanup guide](docs/CLOUD_CLEANUP_GUIDE.md).

## Demo video

**Pending — no recording or video link has been provided.** The course requires a video of at most 10 minutes, linked here before submission (brief deadline: December 13, 2026, 23:59). Show one minute of idea/architecture, four minutes of synthetic live workflows/Entra/database/S3/Lambda/GA4, four minutes of Terraform/state/PR/main/OIDC/secrets, and one minute of costs/limitations. Show genuine console evidence with sensitive fields hidden. The Turkish rehearsal script is owner-only and is not part of this Git publication.

## Source map

`frontend/` contains Angular; `backend/CloudProject.Api/` the .NET domain/API and adapters; `backend/ToothFairy.ImageProcessor/` the S3 handler; `infra/` the cloud roots; `.github/workflows/` the protected delivery; `tests/e2e/` and `scripts/` the verification/operator tooling. Supporting [architecture](docs/ARCHITECTURE.md), [API contract](docs/API_CONTRACT.md), [local user guide](docs/LOCAL_USER_GUIDE.md) and [security design](docs/SECURITY_DESIGN.md) remain public technical documentation. Original SVG assets and [Skia license notices](docs/licenses/SkiaSharp-LICENSE.txt) are retained.
