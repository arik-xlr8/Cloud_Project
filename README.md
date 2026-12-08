# Tooth Fairy

**Yağız Ömür Arık · Akdeniz University — Computer Engineering**

Tooth Fairy is a Turkish orthodontic practice management application developed as an individual Cloud Computing term project. Orthodontists manage patients, appointments, appointment-linked procedures, an interactive odontogram, manual patient warnings, supervisor reviews, reminders and private images. Administrators manage accounts without access to clinical workspaces. The interface includes mobile forms and light/dark themes.

## Demonstration and live application

### [Watch the final English demonstration on YouTube — 8 minutes 45 seconds](https://youtu.be/eTMUcLyXjYU)

The owner supplied the final recording. On **December 9, 2026**, YouTube returned a playable, non-private video with a duration of **525 seconds**, below the ten-minute limit. This verifies link accessibility and duration, not an independent audit of every scene in the recording.

- **[Open Tooth Fairy](https://tfweb720a0b85.z16.web.core.windows.net)** — Azure frontend returned **HTTP 200** on December 9, 2026, at 00:28 Istanbul time.
- **[AWS API health](https://b92jhrmo4d.execute-api.eu-north-1.amazonaws.com/api/health)** — returned **HTTP 200 / healthy** during the same check. This public probe does not repeat authenticated workflow tests.
- **[Source repository](https://github.com/arik-xlr8/Cloud_Project)** — application, infrastructure and delivery workflows.

This is a synthetic-data academic demonstration, not a production clinical service. Access uses existing application accounts or explicitly linked Microsoft identities; credentials are not published. Submission deadline: **December 13, 2026, 23:59, Europe/Istanbul**.

**Outstanding course requirement:** PR checks, Terraform plans and OIDC-based main releases work, but deployment currently requires a manual workflow dispatch. A merge into main does **not** automatically deploy. Requirement 11 is therefore not fully satisfied under the requested merge-triggered interpretation.

## Architecture

```mermaid
flowchart LR
  U[Browser: Angular] -->|HTTPS static assets| AZ[Azure Blob static website]
  U -->|PKCE sign-in| E[Microsoft Entra ID]
  U -->|HTTPS API and temporary memory bearer| GW[AWS HTTP API: Stockholm]
  GW --> API[.NET 10 API Lambda]
  API --> DB[DynamoDB]
  API --> SM[Secrets Manager: upload intent HMAC]
  API --> DP[SSM SecureString: Data Protection keys]
  U -->|Authorized signed POST| IN[Private S3 incoming prefix]
  IN -->|ObjectCreated| L[Image processor Lambda]
  L --> SM
  L --> DB
  L --> OUT[Private S3 original and thumbnail]
  U -->|Authorized short-lived signed GET| OUT
  U -.->|Explicit consent: app_action| GA[GA4]
  GH[GitHub Actions] -.->|Scoped temporary OIDC identities| AZ
  GH -.->|Scoped temporary OIDC identities| API
```

| Provider / component | Responsibility and selection rationale |
| --- | --- |
| Azure Blob static website, North Europe | Serves the real Angular frontend over provider HTTPS. Static storage avoids an always-on application server and the subscription's unavailable App Service F1 allocation. Separate private Blob containers hold Azure Terraform state. |
| Microsoft Entra ID | Supplies the required Microsoft identity provider and supports MSAL/PKCE with backend token validation. |
| AWS HTTP API and .NET 10 Lambda, eu-north-1 | Runs the existing .NET API on demand. This preserves the chosen application stack without provisioning a VM, load balancer or NAT gateway. |
| DynamoDB | Persists owner-scoped application records, sessions and concurrency guards with on-demand capacity. SQLite remains the local development database. |
| Private S3 and image processor Lambda | Stores uploaded originals/thumbnails; a genuine S3 `ObjectCreated` event starts asynchronous image processing. The event-driven function is distinct from the HTTP API Lambda. |
| Secrets Manager and SSM SecureString | Hold the upload-intent signing secret and encrypted runtime Data Protection keys outside source and Terraform inputs. |
| GA4 | Records one allowlisted custom event through direct integration; no Tag Manager is required. |
| GitHub Actions and Terraform | Provide reviewed plans, separate temporary cloud identities and protected releases. Private Azure Blob/S3 backends preserve state and locking. |

The **Azure-hosted browser application communicates with AWS over HTTPS**. It downloads Angular from Azure, calls the AWS API, obtains authorization for a private S3 upload, and displays the processed result. AWS validates identity, session, role and workspace ownership. This is a functional cross-cloud application; the two providers do not host unrelated demonstrations.

## Verification and evidence

The current application deployment is commit `4b12440cb976e57271f675d68647a73af715df3d`; subsequent documentation updates do not deploy application code. The evidence below combines prior authenticated cloud acceptance with the dated public availability check above. Internal reports, state, plans, credentials and private clinical images are not publication artifacts.

| # | Mandatory course requirement | Status and actual evidence |
| --- | --- | --- |
| 1 | Functional Azure/AWS multi-cloud architecture | **VERIFIED:** the actual Azure page performed authenticated AWS API calls and private uploads. [API client](frontend/src/app/shared/api.service.ts), [Azure resources](infra/azure/main.tf), [AWS resources](infra/aws/main.tf). |
| 2 | Browser-based frontend | **VERIFIED:** published Angular screens, mobile routes, themes and navigation were exercised; 27 deployed asset hashes matched the approved release. [Routes](frontend/src/app/routes.ts). |
| 3 | Backend API | **VERIFIED:** live API operations, anonymous 401, role 403 and foreign-owner 404 checks; current public health is 200. [API](backend/CloudProject.Api/Program.cs). |
| 4 | Persistent database | **VERIFIED:** a synthetic DynamoDB patient survived logout/new login; concurrent appointment requests produced one success and one conflict. [Document store](backend/CloudProject.Api/Storage/DynamoDocumentStore.cs). |
| 5 | Event-triggered serverless function | **VERIFIED:** a real S3 upload triggered the processor and produced a ready thumbnail; duplicate/late-event checks passed. [Processor](backend/ToothFairy.ImageProcessor/Function.cs), [S3 notification](infra/aws/main.tf). |
| 6 | Private object storage | **VERIFIED:** signed upload/read succeeded, anonymous access was denied and another owner could not read the object. [S3 adapter](backend/CloudProject.Api/Storage/CloudObjects.cs). |
| 7 | Managed secrets | **VERIFIED:** Secrets Manager HMAC signing/validation and managed encrypted-key use worked; secret values were not printed or retrieved for inspection. [Runtime infrastructure](infra/aws/main.tf). |
| 8 | Entra authentication and backend validation | **VERIFIED:** real Microsoft account linking/sign-in plus 14 bound-session, renewal, logout and role checks. Backend validates signature, issuer, audience, scope and the bound application session. [Token validator](backend/CloudProject.Api/Auth/EntraTokenValidator.cs), [sessions](backend/CloudProject.Api/Auth/ServerlessSessions.cs). |
| 9 | GA4 custom event | **VERIFIED:** Google collection returned HTTP 204; the owner confirmed `app_action` with `action=dashboard_opened` in GA4 Realtime. [Analytics implementation](frontend/src/analytics.ts). |
| 10 | Terraform and remote state | **VERIFIED:** four private remote states preserve 86 managed resource identities; five roots validate and 17 infrastructure tests passed. Four full plans using the deployed packages showed no changes. [Infrastructure roots](infra). |
| 11 | PR checks/plans and deployment on merge to main using OIDC | **INCOMPLETE:** PR checks/plans and actual Azure/AWS OIDC plan/apply/publish identities are verified. A protected manual main release succeeded. Automatic deployment following a merge is **NOT STARTED**: [`cloud-deploy.yml`](.github/workflows/cloud-deploy.yml) has only `workflow_dispatch`. |

Public workflow evidence:

- [Implementation PR #1](https://github.com/arik-xlr8/Cloud_Project/pull/1), [successful PR quality](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47959618710) and [PR Terraform/OIDC plan](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47959618716).
- [Reviewed main plan](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47960647659) and [successful manually dispatched main deployment](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47961471682).
- [Post-deployment zero-change plan](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47963202002).
- [Documentation PR #3](https://github.com/arik-xlr8/Cloud_Project/pull/3), [successful protected PR plan](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47976892529/attempts/2) and [successful merged-main quality](https://github.com/arik-xlr8/Cloud_Project/actions/runs/47979154785). This plan proposed only two rebuilt Lambda package hashes; it was not applied.

The December 8 regression baseline is **284 passed tests**: 188 backend, 56 frontend, 20 browser, 17 Terraform and 3 optional Worker tests, plus **30 native Windows console cases** for Turkish usernames. A separate **16/16** live follow-up verified back/forward filter restoration, mobile routed editing and themes. These results are not physical Safari or full accessibility certification. Documentation changes reuse this evidence; required repository CI still runs automatically.

## Authentication and privacy

Local credentials and explicitly linked Microsoft identities map to the same internal account. Account linking requires the Tooth Fairy password; a Microsoft password belongs only in Microsoft's sign-in window. Administrators cannot access clinical workspaces. Active status, session revocation, roles and owner isolation are enforced server-side.

Provider-hosted cross-origin operation uses short-lived **in-memory** bearer tokens and a seven-day absolute session boundary. Tokens are not stored in browser local/session storage; a full reload can require sign-in. Local development uses secure cookies and CSRF protection. CORS permits only configured origins. Private image URLs expire; an issued signed read may remain usable for up to 60 seconds.

GA4 stream `G-31NKR4WPM3` requires explicit consent, disables automatic page views and advertising personalization, and allows only generic `app_action` / `dashboard_opened`. The owner confirmed Enhanced Measurement and automatic measurements are off. The inspected payload excludes patient/clinical data, usernames, application user IDs, sensitive URLs and tokens. Shared aggregate identifiers make GA4 user/session counts unsuitable as individual-user metrics; Google still receives ordinary browser/network metadata.

## Local development

Use the version pins in [.node-version](.node-version), [global.json](global.json) and the [toolchain guide](docs/TOOLCHAIN.md). The Windows scripts install tools inside the ignored project-local `.tools/` directory.

```powershell
./scripts/Install-LocalTools.ps1
. ./scripts/Use-LocalTools.ps1
./scripts/Install-Dependencies.ps1

# Only for an empty local account store; never resets existing accounts.
./scripts/Initialize-LocalAccounts.ps1
./scripts/Start-Local.ps1
# When finished:
./scripts/Stop-Local.ps1
```

Open **https://localhost:4200**. The local self-signed certificate requires a localhost browser exception. Angular proxies the HTTPS API on port 5443; process health is `http://127.0.0.1:5080/api/health`. SQLite, local images, keys and account configuration remain in ignored `.local/` directories. Initialization uses masked interactive password input.

For relevant verification use the project's targeted tests. The full `./scripts/Validate.ps1` requires manual local servers to be stopped, Java 17+ for DynamoDB Local (`python scripts/install-dynamodb-local.py`) and `Amazon.Lambda.Tools` 7.0.0 in `.tools/lambda-tools`. See [local user guide](docs/LOCAL_USER_GUIDE.md) and [acceptance criteria](docs/ACCEPTANCE_CRITERIA.md).

## Terraform deployment and remote state

Existing infrastructure, the administrator and HMAC are initialized. **Do not re-bootstrap, reset accounts or reinitialize secrets.**

| Terraform root | Private backend / state key | Managed scope |
| --- | --- | --- |
| `infra/bootstrap/azure` | Azure Blob `tfstate` / `bootstrap/azure.tfstate` | State storage/access; 9 objects |
| `infra/azure` | Azure Blob `appstate` / `application/azure.tfstate` | Frontend, Entra and application OIDC; 27 objects |
| `infra/bootstrap/aws` | S3 / `bootstrap/aws.tfstate` | State storage and CI trust/boundaries; 23 objects |
| `infra/aws` | S3 / `application/aws.tfstate` | API, persistence, images and runtime permissions; 27 objects |

Azure state uses Entra authentication, restricted network access and Blob lease locking. AWS state uses temporary credentials, encryption, versioning and native S3 lockfiles. The optional `infra/edge` root is not deployed. State and raw plan files are private and excluded from Git.

An authorized operator authenticates with `az login` and `aws login --region eu-north-1`, selects the approved account, and creates ignored backend/variable files from the root-specific `.example` files. Existing environments retain their configured backends; do not use `-migrate-state` casually. No permanent AWS access keys are needed.

```powershell
. ./scripts/Use-LocalTools.ps1
./scripts/Test-TerraformAuthentication.ps1 -EvidenceDirectory .cache/operator-auth
python scripts/package-lambda.py
terraform -chdir=infra/azure init -input=false -backend-config=azure.backend.hcl
terraform -chdir=infra/aws init -input=false -backend-config=aws.backend.hcl
terraform -chdir=infra/azure validate
terraform -chdir=infra/aws validate
# Read-only inspection; keep all outputs private.
terraform -chdir=infra/azure plan -input=false -lock=false
terraform -chdir=infra/aws plan -input=false -lock=false
```

Read-only plan identities cannot take a write lease, hence `-lock=false`; apply retains normal locking. Freshly rebuilt ZIPs can change `source_code_hash` even without a functional source change. Review these differences rather than suppressing them. Application release follows the protected workflow below. Initial provisioning, state bootstrap and trust changes require a separate privileged review. [State runbook](docs/TERRAFORM_BOOTSTRAP_GUIDE.md).

## GitHub Actions CI/CD and OIDC

The actual trigger behavior is:

| Workflow | Trigger | Effect |
| --- | --- | --- |
| [`ci.yml`](.github/workflows/ci.yml) | Pull request, push to main, reusable call | Quality, tests, Terraform validation and secret scans; no deployment |
| [`cloud-plan.yml`](.github/workflows/cloud-plan.yml) | Same-repository pull request or manual dispatch | Protected read-only Terraform plans using Azure/AWS OIDC |
| [`cloud-deploy.yml`](.github/workflows/cloud-deploy.yml) | **Manual `workflow_dispatch` only** | Approved main application apply/publish; **not automatically started by merging** |

Main requires successful `quality` and `plan` checks, including for administrators. Cloud jobs use an isolated, one-job Linux runner labelled `tooth-fairy-trusted`. Fork code receives no cloud credentials. A reviewed PR needs its exact `refs/pull/<number>/merge` environment permission and required reviewer approval; remove the temporary PR permission after closure.

To deploy an explicitly approved release: wait for quality on the exact main commit, obtain its protected main plan, review private changes and digest, then dispatch **Approved main cloud release** with `activate=true`, `approved_commit` and `approved_change_digest`. Approve the existing `production-infrastructure` and `production-deployment` gates. The workflow verifies the exact commit/digest, applies reviewed plans with locking, publishes Lambda/Angular artifacts and runs public smoke checks. Raw plans are not public artifacts.

Plan, apply and publisher jobs have separate temporary Azure/AWS identities. Exact repository/environment subjects and audiences constrain OIDC. Runtime IAM boundaries and state scopes are Terraform-managed; no long-lived cloud deployment credentials are stored in Actions. The single-owner repository permits owner self-review and does not claim independent two-person approval. Completing merge-triggered deployment requires a separately reviewed workflow change that preserves these controls.

## Cost estimate and actual cost evidence

The course limit is **USD 30 total**. Existing **USD 5 monthly budget alerts on both Azure and AWS** were verified on December 8 and retained; the Azure screenshot below also displays its USD 5/month budget. Alerts are not spending caps. No AWS paid-plan upgrade, VM, NAT gateway or paid hosting fallback was introduced.

The reproducible workload model (`python scripts/estimate-serverless-costs.py`) estimates **USD 0.614257 per 7 days** and **USD 1.930470 per 30 days**, including a USD 0.20 reserve per period, before tax/credits/free offsets. Concentrating all modeled monthly traffic into one week raises that estimate to **USD 1.392654**, exceeding the owner's USD 1 weekly target. Assumptions and price inputs are in [cost estimates](docs/COST_ESTIMATE.md); these modeled amounts are not provider invoices or a guaranteed ceiling.

The owner supplied the following real screenshots on **December 9, 2026**. Only sensitive identity/browser fields were covered with opaque black masks. Originals remain local; all pixels outside the masks were verified identical, including costs, dates, provider labels and the budget display.

| Screenshot | Displayed amount and period | Interpretation |
| --- | --- | --- |
| Azure Cost analysis | **Actual cost < USD 0.01**, December 2026; **forecast USD 6.08**; budget **USD 5/month** | Subscription view with application/state resource-group breakdown. The USD 6.08 forecast is not an actual charge; it exceeds the displayed budget and the workload model, so costs need continued monitoring. |
| AWS Cost Explorer | **USD 0.04 total**, selected range **December 1, 2025–December 9, 2026**, monthly granularity | Account/report-level view with one applied filter and a December 2026 bar. It is not a project-only allocation, a December-only date filter, or evidence of settled out-of-pocket payment. |

### Azure actual cost and budget

![Azure Cost analysis: actual cost below USD 0.01, December 2026, forecast USD 6.08 and USD 5 monthly budget](docs/images/azure-actual-cost.png)

### AWS actual cost view

![AWS Cost Explorer: USD 0.04 total for December 1, 2025 through December 9, 2026](docs/images/aws-actual-cost.png)

The screenshots do not separately establish gross usage, promotional-credit deductions, tax or settled cash payment. An earlier December 8 API observation returned Azure project pretax usage **USD 0.0001841**, and AWS account usage **USD 0.0002724** offset by **USD 0.0002724** credit (estimated net zero). Those older figures have different timing/scope and must not replace the newer displayed values. Billing can lag. A paid invoice and complete final project cost are not independently verified. [Azure metric definition](https://learn.microsoft.com/en-us/rest/api/cost-management/query/usage?view=rest-cost-management-2025-03-01), [AWS metric definition](https://docs.aws.amazon.com/aws-cost-management/latest/APIReference/API_GetCostAndUsage.html).

## Individual contribution

**Yağız Ömür Arık**, Akdeniz University — Computer Engineering, is the sole student contributor and project owner. He defined and approved product requirements, UI behavior and architecture; configured cloud accounts, budgets and GA4; completed secure initialization and Microsoft/GA4 acceptance; reviewed publication gates; and produced the final English demonstration and actual billing screenshots.

Implementation, infrastructure code, tests, debugging and documentation were developed with **Codex assistance under the owner's direction**. This attribution does not present AI-assisted work as independently handwritten student code. The owner remains responsible for review, understanding and compliance with the course's assistance policy. [Contribution record](docs/CONTRIBUTIONS.md).

## Justified manual and runtime exceptions

| Item | Reason |
| --- | --- |
| Existing accounts and USD 5 budgets | Owner-created prerequisites before provisioning; preserved to avoid duplicate alerts or destructive adoption. |
| GA4 property/stream and automatic-measurement settings | Owner-managed console configuration; application integration and privacy controls are versioned. |
| Initial administrator and HMAC values | Secure interactive initialization keeps passwords/signing material out of source, state and CI. Cloud secret resources and permissions are Terraform-managed. |
| Runtime SSM Data Protection keys | The framework creates encrypted values under a narrow Terraform-managed permission prefix; changing key material is not a Terraform input. |
| API Gateway service-linked role | AWS creates this service role automatically; it is not an arbitrary manually created application resource. |
| GitHub repository, review gates and disposable runner | Platform bootstrap is configured through authenticated management; workflows and cloud trust definitions are versioned. |
| Microsoft account linking/consent | An authenticated user deliberately links their own identity; Terraform does not manage user passwords or consent. |
| Custom DNS | Not deployed. Provider HTTPS is used; existing domain, website, email and nameservers remain untouched. |

## Known limitations and future improvements

- **Course delivery gap:** automatic deployment after merging into main is not implemented. Protected manual OIDC deployment is demonstrated; it is not a substitute claim for an automatic trigger.
- Physical iPhone Safari, screen-reader and actual 200% zoom acceptance are incomplete. Mobile Chromium emulation and positive owner phone experience are separate evidence.
- This is a small synthetic-data workload. No production clinical assurance, dedicated customer-managed keys, DynamoDB PITR or comprehensive recovery/rollback exercise is claimed.
- Provider-domain authentication uses in-memory bearer sessions; a reload can require login. Custom-domain work is deferred and requires separate DNS authorization.
- Future work could close the CI trigger gap, complete physical/accessibility acceptance, test recovery and evaluate monitoring/retention improvements within an approved budget. No new clinical features or spending are implied by this list.

## Cleanup after grading approval

Keep the live application available for grading. **Cleanup requires separate explicit owner approval after recording and confirming grading/retention requirements.**

1. Inventory only project-owned resources and delayed costs; preserve unrelated resources and existing budgets.
2. Securely back up the four authoritative states and any data/key recovery material that must be retained. Never put these files in Git or the video.
3. Review application destroy plans while remote-state backends remain available. Deletion-protection changes, S3 object versions/delete markers and runtime key deletion require explicit review. Keep `force_destroy=false` and honor secret recovery windows.
4. Only after application teardown, separately review state migration/bootstrap teardown. Do not use an account-wide deletion sweep, forced unlock or replacement empty state.
5. Preserve approved academic evidence and check residual resources/costs. Follow the [ordered cleanup guide](docs/CLOUD_CLEANUP_GUIDE.md).

## Source map

`frontend/` contains Angular; `backend/CloudProject.Api/` the .NET API; `backend/ToothFairy.ImageProcessor/` the S3 event handler; `infra/` Terraform roots; `.github/workflows/` CI/CD; and `tests/e2e/` plus `scripts/` verification and operator tools. See [architecture](docs/ARCHITECTURE.md), [API contract](docs/API_CONTRACT.md), [security design](docs/SECURITY_DESIGN.md) and [Skia license notices](docs/licenses/SkiaSharp-LICENSE.txt).
