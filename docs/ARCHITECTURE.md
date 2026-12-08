# Tooth Fairy architecture

Phase 4A provisioned approved Alternative B: dedicated Azure Blob infrastructure/Entra registrations and AWS .NET 10 Lambda/HTTP API/DynamoDB/private S3/managed authentication infrastructure. The local SQLite/private-file product is unchanged. Angular and production account/HMAC initialization remain Phase 4B work. F1 and Cosmos DB are retired. [Actual verification](PHASE_4A_VERIFICATION.md).

```mermaid
flowchart LR
  B[Browser: existing Angular UI] -->|Public HTTPS assets| Z[Azure Blob static website]
  B -->|PKCE popup| E[Microsoft Entra ID]
  B -->|HTTPS cookie or memory bearer; Entra also JWT| G[AWS HTTP API]
  G --> A[Existing ASP.NET Core API on dotnet10 Lambda]
  A --> D[DynamoDB: clinical and identity records]
  A --> K[SSM SecureString: Data Protection keys]
  A --> M[Secrets Manager: upload intent signing]
  B -->|Constrained signed POST| S[Private S3 incoming]
  S -->|ObjectCreated incoming only| P[Separate .NET image Lambda]
  P --> D
  P --> M
  P --> O[Private S3 originals and thumbnails]
  A -->|Owner-authorized short-lived URL| B
  B -->|Exact-version signed GET| O
  B -.->|Consent; sanitized custom event| GA[GA4]
```

The final demonstration will publish Angular to Azure and show it communicating with AWS; Phase 4A hosts only a harmless verification text object. Azure remote state alone is not the functional multi-cloud demonstration. The optional Cloudflare static Worker supplies custom-domain TLS while fetching the Azure origin; provider-assigned URLs work without it.

## Implemented boundaries

| Component | Local production implementation | Real cloud evidence |
| --- | --- | --- |
| API | Existing ASP.NET pipeline, AWS HTTP API v2 adapter | Managed dotnet10 deployed; health 200 and anonymous clinical 401 |
| Persistence | DynamoDB SDK adapter, strong indexed queries and fenced atomic publication | Actual ACTIVE on-demand encrypted table; empty directory; persistence workflow pending |
| Images | Direct 5,000,000-byte S3 POST, signed intent, event processor/private thumbnails | Private bucket, deployed processor and incoming-only notification verified; genuine upload chain pending |
| Authentication | Passwords, Entra validation/linking, rotating memory bearer/optional cookies | Registrations/scopes verified; one Standard SecureString created by API; account/HMAC initialization and Entra sign-in pending |
| Frontend | Path routing, public config, static bridge, keyless upload | Actual keyless static configuration and synthetic OAuth write/HTTPS read; Angular unpublished |
| Infrastructure | Five validated roots, disabled OIDC workflows | 50 Terraform-managed objects, original 14 preserved, both application drift checks clean |

No business data depends on persistent Lambda filesystem state. Two framework-dependent Linux x64 ZIPs use managed `dotnet10`; Skia native assets are ELF. The official AWS runtime supports Stockholm. Local transport tests run the real SDK adapter; real API liveness/denial now executes in AWS; authenticated workloads, image execution and representative cold-start performance remain Phase 4B gates.

The HTTP API uses Lambda proxy payload v2.0. JSON mutations are bounded at 64 KB. API Gateway's 10 MB limit does not remove Lambda's 6 MB synchronous payload constraint or base64 overhead: the full existing image limit uses direct S3 POST, never a 5 MB JSON/base64 upload through Lambda.

## Keyless account management

The new public StorageV2 account uses AzAPI 2.14 ARM GET/PUT because AzureRM account Read unconditionally lists and persists account keys, even when Shared Key is disabled. The actual Azure service/SKU remains Standard LRS, North Europe. AzureRM configures the static website through Entra. Only the verified owner has initial `$web` Blob Data Contributor; future CI remains disabled. Existing private state accounts are untouched.

## Image workflow

Authorization validates the active orthodontist, owned/nonarchived patient, optional owned procedure, existing count/daily limits, exact declared size/type/SHA256 and idempotency key. A five-minute policy fixes the incoming key, size, content type, checksum, encryption and HMAC metadata. The policy remains replayable until expiry; processing pins an accepted object version.

The genuine S3 event entry point checks source/region and decodes the key. The worker validates the signed intent, timestamp, actual checksum/type/size and bounded image decode, produces an original and 512-pixel thumbnail in separate prefixes, then commits exact S3 versions and ready state. Incoming-only notification prevents recursion. A persistent lease and version binding handle duplicates and partial retry. Tombstones precede deletion, so deletion during processing or a late upload cannot resurrect an attachment. Incoming versions expire after one day; accepted originals/thumbnails do not expire behind live metadata. Failed-event reconciliation uses the bounded event-age window.

Private retrieval checks current account/ownership and returns an exact-version HTTPS URL valid for 60 seconds. Neither URLs nor keys enter analytics. API/runtime logs omit bodies, clinical paths and token values; worker failures redact SDK messages before Lambda error serialization.

## Retained product and limits

Patients/warnings, calendar, appointment-bound procedures, odontogram, review history/switches, reminders, images, administrator restrictions, Turkish UI, dark mode and mobile navigation remain. Quota tracking stays inactive. Local credentials and data are not promoted to cloud automatically.

The partition serialization/whole-owner projections suit a small academic practice, not a large multi-tenant clinic. No real clinical data, outbound patient notifications or medical interpretation is allowed. Durable-history compaction, live cloud denial tests, real iPhone Safari, real GA4 payload evidence, GitHub environment protection and cost measurements remain release gates.

Details: [DynamoDB](DYNAMODB_MIGRATION.md), [authentication](SERVERLESS_AUTHENTICATION.md), [hosting/DNS](STATIC_FRONTEND_DEPLOYMENT.md), [CI/CD](CI_CD_PLAN.md), [costs](COST_ESTIMATE.md), [current verification](PHASE_4A_VERIFICATION.md).

Official runtime references: [AWS .NET 10 regional support](https://aws.amazon.com/about-aws/whats-new/2026/01/aws-lambda-dot-net-10/), [ASP.NET Lambda hosting](https://github.com/aws/aws-lambda-dotnet/blob/master/Libraries/src/Amazon.Lambda.AspNetCoreServer.Hosting/README.md), [Lambda quotas](https://docs.aws.amazon.com/lambda/latest/dg/gettingstarted-limits.html).
