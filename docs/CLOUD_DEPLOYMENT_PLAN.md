# Cloud deployment status and next gate

**Phase 4A COMPLETE; Phase 4B explicitly authorized and in progress, December 8, 2026.** The owner confirmed successful administrator/HMAC initialization and explicitly authorized frontend publication and actual AWS application verification. [Current Turkish evidence](PHASE_4B_VERIFICATION.md); [preserved Phase 4A evidence](PHASE_4A_VERIFICATION.md). Never rerun bootstrap or either initialization. Phase 5 remains unapproved.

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

## Phase 4B sequence — authorized, current execution

1. Reconfirm identities, temporary sessions, gross forecast, credits/budgets, resource inventory and clean plans. Reuse current state; do not recreate resources. Current limits remain USD 1/7 days and USD 2/30 days, with proportional activity.
2. **Completed:** owner initialized HMAC and the strong Administrator. Unicode console remediation and targeted tests are documented in [MANUAL_SETUP.md](MANUAL_SETUP.md). Preserve both; no retry is required.
3. **Completed:** real API/Entra runtime config, memory bearer, cookie origins empty, GA4 disabled; Angular/bridge/CSP published using Entra at `$web` scope, assets first and index last. No old object was removed. Live public deployment checks passed 45/45, including desktop/mobile browser rendering and strict CORS.
4. **Verified selected live flows:** existing Administrator login/clinical denial; two synthetic Orthodontists with forced password change and later deactivation; refresh replay/revocation. The owner explicitly linked Microsoft with application-password proof and completed actual Entra login, session binding, renewal and logout (14/14). Real physical iPhone Safari and broader reset/Entra deactivation acceptance remain open. A permanent clinical user is still created privately through the admin UI when needed.
5. **Verified selected live flows:** one synthetic DynamoDB patient survives new login; idempotency/stale ETag/owner denial passed; actual browser signed S3 upload triggered a private thumbnail through Lambda. Cold starts, billed duration and request units were recorded. SSM instance replacement/decrypt, simultaneous appointment races and S3 duplicate/delete races remain open; no additional infrastructure was provisioned to force those scenarios.
6. Configure and inspect consent-gated GA4 only under its approval; disable automatic measurement and collect real DebugView/network evidence.

## Phase 5 and optional domain — still deferred

GitHub is public and the immutable repository subject matches existing private configuration. Create three separately scoped plan/apply/deploy identities only under a reviewed future plan; verify environment protections/reviewers, runtime boundary, state grants and trusted runner networking. Do not widen the state firewall or run untrusted PR code on a persistent trusted runner. Real Azure/AWS OIDC and workflow activation belong to Phase 5; account/repository settings are not yet verified.

Custom domain, ACM and Cloudflare Worker remain optional and unprovisioned. Existing Cloudflare authoritative DNS/Hostinger access limits do not block provider HTTPS. No DNS/nameserver/root/email change is authorized. Follow [static hosting](STATIC_FRONTEND_DEPLOYMENT.md) only after a separate decision.

All F1/Cosmos/paid hosting substitutions remain prohibited. [Cleanup](CLOUD_CLEANUP_GUIDE.md) requires separate approval; no automatic destroy.
