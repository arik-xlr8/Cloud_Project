# Tooth Fairy

Turkish orthodontic practice management for a multi-cloud term project. The local application preserves patients and warnings, appointment-bound procedures, odontogram, review history, reminders, private images, administrator controls, dark mode and mobile navigation. Quota tracking remains inactive.

**Phase 4B publication and core AWS workflow are verified:** Angular is live on Azure North Europe and uses the existing AWS Stockholm backend. The owner successfully initialized HMAC and the Unicode administrator; neither was recreated. Real local/Microsoft login, role/owner boundaries, DynamoDB persistence, private S3 upload and event-triggered Lambda thumbnails passed. The owner explicitly linked Microsoft to the existing administrator; two synthetic test accounts were retained inactive. Physical iPhone Safari and other explicitly listed acceptance checks remain open in the report. Phase 5 is VERIFIED: real GA4 collection and owner-confirmed Realtime ingestion, protected PR plans, and a successful main release using separate temporary Azure/AWS OIDC identities. Phase 6 is not authorized.

[Current Turkish verification](docs/PHASE_5_VERIFICATION.md) · [Architecture](docs/ARCHITECTURE.md) · [Requirements](docs/REQUIREMENTS_TRACEABILITY.md) · [Costs](docs/COST_ESTIMATE.md)

```mermaid
flowchart LR
  B[Angular in browser] --> Z[Azure Blob public assets]
  B --> E[Microsoft Entra]
  B --> G[AWS HTTP API]
  G --> A[Existing .NET 10 API Lambda]
  A --> D[DynamoDB]
  A --> K[Secrets Manager and SSM]
  B -->|Authorized direct upload| S[Private S3]
  S -->|ObjectCreated| P[.NET image Lambda]
  P --> D
  P --> S
```

## Actual provider addresses

- Published frontend: https://tfweb720a0b85.z16.web.core.windows.net — Angular, runtime configuration and authentication bridge; HTTPS uses the provider certificate.
- API: https://b92jhrmo4d.execute-api.eu-north-1.amazonaws.com — `/api/health` returns 200; anonymous clinical requests return 401.

These endpoints now support the verified synthetic cloud workflow. See the report for the remaining manual acceptance boundaries; no real clinical data was used.

## Local development

```powershell
# First machine setup only:
./scripts/Install-LocalTools.ps1
. ./scripts/Use-LocalTools.ps1
./scripts/Install-Dependencies.ps1
./scripts/Initialize-LocalAccounts.ps1

./scripts/Start-Local.ps1
# Later:
./scripts/Stop-Local.ps1
```

Open **https://localhost:4200**. The project-local self-signed certificate needs a localhost browser exception; no system trust change is required. Angular proxies the API to HTTPS localhost:5443; public process health is http://127.0.0.1:5080/api/health. Existing local account credentials and display names remain in private local data. Initialization uses masked input and never resets existing accounts.

Optional synthetic seed/reset tools remain explicit in [the local guide](docs/LOCAL_USER_GUIDE.md). No automatic patient fixtures or cloud migration run at startup. `.local/` contains private SQLite, attachments, keys and TLS files and is ignored.

## Verification tools

Use project-local Node/.NET/Terraform from `Use-LocalTools.ps1`. DynamoDB tests require Java 17+ and `python scripts/install-dynamodb-local.py`. Packaging requires `dotnet tool install Amazon.Lambda.Tools --version 7.0.0 --tool-path .tools/lambda-tools`. Neither is a system-wide installation.

Stop manual local servers before `./scripts/Validate.ps1`; browser tests start isolated servers and use synthetic data. Validation covers app checks, DynamoDB Local, compiled static routing, edge proxy, two Linux Lambda ZIPs and five Terraform roots in isolated copies with remote backends disabled. Phase 4A passed 183 application, 3 Worker and 17 infrastructure tests; these were not unnecessarily repeated. The Unicode blocker correction separately passed 67 backend/operator, 12 frontend and 30 native-console cases. Phase 4B added 45 live public-deployment, 31 authenticated AWS and 14 real Entra checks: 90 passed. See [the current report](docs/PHASE_4B_VERIFICATION.md) for evidence and remaining physical Safari/full-acceptance checks.

## Repository

| Path | Purpose |
| --- | --- |
| frontend/ | Existing Angular product plus public runtime config, MSAL and direct uploads |
| backend/CloudProject.Api/ | .NET 10 domain/API with SQLite and DynamoDB adapters |
| backend/ToothFairy.ImageProcessor/ | Real S3 event handler and private thumbnail processing |
| tools/ToothFairy.Local/ | Masked local account/demo/certificate operations |
| tools/ToothFairy.Cloud/ | Guarded Unicode-safe initialization; owner completed both operations, do not rerun |
| infra/bootstrap/ | Existing Azure/AWS remote-state definitions |
| infra/azure/, infra/aws/ | Provisioned application infrastructure, private remote state |
| infra/edge/, functions/edge/ | Optional Cloudflare static HTTPS proxy |
| scripts/, tests/e2e/ | Local verification and protected cloud delivery helpers |
| .github/workflows/ | Local quality; gated OIDC plan/apply/publish workflows |

## Documentation

[Product requirements](docs/PRODUCT_REQUIREMENTS.md), [data model](docs/DATA_MODEL.md), [API contracts](docs/API_CONTRACT.md), [UI specification](docs/UI_UX_SPECIFICATION.md), [acceptance criteria](docs/ACCEPTANCE_CRITERIA.md), [DynamoDB migration](docs/DYNAMODB_MIGRATION.md), [serverless authentication](docs/SERVERLESS_AUTHENTICATION.md), [static hosting/DNS](docs/STATIC_FRONTEND_DEPLOYMENT.md), [security](docs/SECURITY_DESIGN.md), [CI/CD](docs/CI_CD_PLAN.md), [provisioning sequence](docs/CLOUD_DEPLOYMENT_PLAN.md), [bootstrap](docs/TERRAFORM_BOOTSTRAP_GUIDE.md), [analytics](docs/ANALYTICS_PLAN.md), [toolchain](docs/TOOLCHAIN.md), [roadmap](docs/PROJECT_ROADMAP.md).

Earlier PHASE verification evidence is preserved; real account associations in public copies were redacted for secure publication. Original SVG assets and [Skia notices](docs/licenses/SkiaSharp-LICENSE.txt) are retained. The deployed application is commit `4b12440cb976e57271f675d68647a73af715df3d`; subsequent documentation commits do not redeploy it. Demonstration video, physical Safari/full acceptance, live rollback demonstration and actual application billing remain outside the verified Phase 5 result.
