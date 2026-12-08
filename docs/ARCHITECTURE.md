# Tooth Fairy architecture

Approved Alternative B is live: dedicated Azure Blob Angular hosting/Entra registrations and AWS Stockholm .NET 10 Lambda/HTTP API/DynamoDB/private S3/managed authentication. Phase 4B completed HMAC/administrator initialization and authenticated deployment; Phase 5 completed GA4 and protected OIDC delivery. Phase 6 reverified the release and selected clinical races. Local SQLite/private files and approved UI behavior are preserved. F1 and Cosmos DB are retired. [public verification summary](../README.md#verification-and-evidence), [public verification summary](../README.md#verification-and-evidence).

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

The actual Azure Angular site communicates with AWS through the browser. Its 27 published files match the approved release. Provider HTTPS hosting uses short-lived in-memory bearer credentials and safe renewal; local development retains secure cookies/CSRF. The optional Cloudflare Worker is implemented/tested but not deployed. Custom DNS is unchanged.

## Implemented boundaries

| Component | Local production implementation | Real cloud evidence |
| --- | --- | --- |
| API | Existing ASP.NET pipeline, AWS HTTP API v2 adapter | Managed dotnet10 deployed; health 200 and anonymous clinical 401 |
| Persistence | DynamoDB SDK adapter, strong indexed queries and fenced atomic publication | Actual encrypted on-demand table; authenticated new-session persistence and concurrent scheduling verified |
| Images | Direct 5,000,000-byte S3 POST, signed intent, event processor/private thumbnails | Actual private upload/ObjectCreated/thumbnail chain, duplicate and tombstone-after-late-upload checks verified |
| Authentication | Passwords, Entra validation/linking, rotating memory bearer/optional cookies | Owner initialization complete; actual Entra link/sign-in and bound session verified; SSM key and HMAC version preserved |
| Frontend | Path routing, public config, static bridge, keyless upload | Actual Angular publication and owner login verified; 27 deployed asset hashes match |
| Infrastructure | Five validated roots, protected OIDC workflows | 86 existing managed objects preserved across four private states; all four current full plans have zero changes |

No business data depends on persistent Lambda filesystem state. Two framework-dependent Linux x64 ZIPs use managed `dotnet10`; Skia native assets are ELF. The official AWS runtime supports Stockholm. Local transport tests run the real SDK adapter; actual AWS authentication, persistence, image processing and request durations were observed in Phase 4B/6. Forced new-instance recovery and broader failure-injection tests remain explicitly unverified.

The HTTP API uses Lambda proxy payload v2.0. JSON mutations are bounded at 64 KB. API Gateway's 10 MB limit does not remove Lambda's 6 MB synchronous payload constraint or base64 overhead: the full existing image limit uses direct S3 POST, never a 5 MB JSON/base64 upload through Lambda.

## Keyless account management

The new public StorageV2 account uses AzAPI 2.14 ARM GET/PUT because AzureRM account Read unconditionally lists and persists account keys, even when Shared Key is disabled. The actual Azure service/SKU remains Standard LRS, North Europe. AzureRM configures the static website through Entra. The scoped OIDC publisher can upload only the reviewed public assets; plan/apply/publish identities are separate. Existing private state boundaries remain intact.

## Image workflow

Authorization validates the active orthodontist, owned/nonarchived patient, optional owned procedure, existing count/daily limits, exact declared size/type/SHA256 and idempotency key. A five-minute policy fixes the incoming key, size, content type, checksum, encryption and HMAC metadata. The policy remains replayable until expiry; processing pins an accepted object version.

The genuine S3 event entry point checks source/region and decodes the key. The worker validates the signed intent, timestamp, actual checksum/type/size and bounded image decode, produces an original and 512-pixel thumbnail in separate prefixes, then commits exact S3 versions and ready state. Incoming-only notification prevents recursion. A persistent lease and version binding handle duplicates and partial retry. Tombstones precede deletion, so deletion during processing or a late upload cannot resurrect an attachment. Incoming versions expire after one day; accepted originals/thumbnails do not expire behind live metadata. Failed-event reconciliation uses the bounded event-age window.

Private retrieval checks current account/ownership and returns an exact-version HTTPS URL valid for 60 seconds. Neither URLs nor keys enter analytics. API/runtime logs omit bodies, clinical paths and token values; worker failures redact SDK messages before Lambda error serialization.

## Retained product and limits

Patients/warnings, calendar, appointment-bound procedures, odontogram, review history/switches, reminders, images, administrator restrictions, Turkish UI, dark mode and mobile navigation remain. Quota tracking stays inactive. Local credentials and data are not promoted to cloud automatically.

The partition serialization/whole-owner projections suit a small academic practice, not a large multi-tenant clinic. No real clinical data, outbound patient notifications or medical interpretation is allowed. Selected live cloud denials, GA4 payload/Realtime, GitHub environment protection and available costs are verified. Durable-history recovery, physical Safari, screen-reader/high-zoom acceptance, advanced failure variants and final course deliverables remain open as classified in Phase 6.

Details: [DynamoDB](DYNAMODB_MIGRATION.md), [authentication](SERVERLESS_AUTHENTICATION.md), [hosting/DNS](STATIC_FRONTEND_DEPLOYMENT.md), [CI/CD](CI_CD_PLAN.md), [costs](COST_ESTIMATE.md), [public verification summary](../README.md#verification-and-evidence).

Official runtime references: [AWS .NET 10 regional support](https://aws.amazon.com/about-aws/whats-new/2026/01/aws-lambda-dot-net-10/), [ASP.NET Lambda hosting](https://github.com/aws/aws-lambda-dotnet/blob/master/Libraries/src/Amazon.Lambda.AspNetCoreServer.Hosting/README.md), [Lambda quotas](https://docs.aws.amazon.com/lambda/latest/dg/gettingstarted-limits.html).
