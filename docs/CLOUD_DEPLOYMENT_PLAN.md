# Cloud deployment status and next gate

**Phase 5 VERIFIED, December 8, 2026; Phase 6 is not authorized.** Phase 4B completed initialization/publication and the named authenticated AWS/Entra checks; Phase 5 completed protected OIDC delivery and real GA4 ingestion. [public verification summary](../README.md#verification-and-evidence); [public verification summary](../README.md#verification-and-evidence). Never rerun bootstrap or either initialization. The table and Phase 4B sequence below preserve earlier provisioning evidence.

| Completed operation | Actual result |
| --- | --- |
| Azure keyless plan/apply | 9 new managed objects; original RG preserved; AzAPI account + AzureRM OAuth static website + Entra API/SPA |
| AWS application backend | Existing private bucket, unique `application/aws.tfstate`, normal lockfiles/encryption |
| AWS plan/apply | 27 new objects including both approved deterministic .NET ZIPs |
| Verification | Actual runtime/IAM/encryption/privacy/trigger/scope configuration; synthetic Azure write/read; API 200/clinical 401 |
| Drift | Azure and AWS saved final plans: exit 0, no changes |
| Preservation | Original 14 objects, two bootstrap states/lineages/serials and existing budgets unchanged |

The first AzureRM account plan was rejected because account Read retrieves keys into state. The corrected AzAPI plan preserves the same service, region and cost without ListKeys. The separate Entra identifier-URI resource owns `identifier_uris`; the parent ignores only that property as required by provider documentation. An initially detected URI-removal drift plan was never applied.

Published frontend: `https://tfweb720a0b85.z16.web.core.windows.net`. Actual API: `https://b92jhrmo4d.execute-api.eu-north-1.amazonaws.com`. The reviewed 26-file Angular/bridge/runtime package is published through Entra OAuth; all public bytes match the reviewed SHA-256 manifest. Preflight found one administrator user row and preserved HMAC version metadata. API startup's Standard SecureString key remains outside Terraform state. Current live verification results and synthetic-data footprint are tracked in the Phase 4B report.

## Phase 4B sequence — preserved execution evidence

1. Reconfirm identities, temporary sessions, gross forecast, credits/budgets, resource inventory and clean plans. Reuse current state; do not recreate resources. Current limits remain USD 1/7 days and USD 2/30 days, with proportional activity.
2. **Completed:** owner initialized HMAC and the strong Administrator. Unicode console remediation and targeted tests are documented in [MANUAL_SETUP.md](MANUAL_SETUP.md). Preserve both; no retry is required.
3. **Completed:** real API/Entra runtime config, memory bearer, cookie origins empty, GA4 disabled; Angular/bridge/CSP published using Entra at `$web` scope, assets first and index last. No old object was removed. Live public deployment checks passed 45/45, including desktop/mobile browser rendering and strict CORS.
4. **Verified selected live flows:** existing Administrator login/clinical denial; two synthetic Orthodontists with forced password change and later deactivation; refresh replay/revocation. The owner explicitly linked Microsoft with application-password proof and completed actual Entra login, session binding, renewal and logout (14/14). Real physical iPhone Safari and broader reset/Entra deactivation acceptance remain open. A permanent clinical user is still created privately through the admin UI when needed.
5. **Verified selected live flows:** one synthetic DynamoDB patient survives new login; idempotency/stale ETag/owner denial passed; actual browser signed S3 upload triggered a private thumbnail through Lambda. Cold starts, billed duration and request units were recorded. SSM instance replacement/decrypt, simultaneous appointment races and S3 duplicate/delete races remain open; no additional infrastructure was provisioned to force those scenarios.
6. **Completed in Phase 5:** consent-gated GA4 payload inspected, real Google HTTP 204 and owner-confirmed Realtime app_action/action=dashboard_opened; automatic page views and Enhanced Measurement remain disabled.

## Phase 5 complete; optional domain deferred

GitHub publication, protected environments/main, exact immutable subjects, separate plan/apply/publish identities, runtime boundaries and scoped state grants are verified. Real PR/main plans and the protected main release passed, followed by a zero-change plan. The deployed application is commit `4b12440cb976e57271f675d68647a73af715df3d`, with 27 public files matching CI hashes. Future releases still require exact-commit quality, private plan review, digest matching and environment gates. Start a fresh one-job trusted runner for a future authorized cloud job; preserve the state firewall and never run unreviewed PR code with cloud credentials. See [CI/CD](CI_CD_PLAN.md).

Custom domain, ACM and Cloudflare Worker remain optional and unprovisioned. Existing Cloudflare authoritative DNS/Hostinger access limits do not block provider HTTPS. No DNS/nameserver/root/email change is authorized. Follow [static hosting](STATIC_FRONTEND_DEPLOYMENT.md) only after a separate decision.

All F1/Cosmos/paid hosting substitutions remain prohibited. [Cleanup](CLOUD_CLEANUP_GUIDE.md) requires separate approval; no automatic destroy.
