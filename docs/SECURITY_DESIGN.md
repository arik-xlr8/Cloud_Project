# Security design: Phase 3C

The production design is implemented locally; no live cloud security assertion is inferred from mocks. Existing local behavior and clinical owner isolation remain mandatory. See [serverless authentication](SERVERLESS_AUTHENTICATION.md) for the exact credential, Entra, revocation and CSRF design.

## Trust boundaries

The browser and all request IDs are untrusted. Only server-resolved internal appUserId selects a clinical partition. Administrator routes cannot read clinical records, warnings or counts. Parent/procedure relationships, roles, active status, ETags and idempotency are enforced on the backend. DynamoDB IAM is service-level; it does not replace per-user ownership enforcement.

Azure's dedicated static account exposes only public compiled assets. State storage remains private with its existing firewall/roles. The API runs in AWS with temporary execution-role credentials. Secrets Manager holds the upload-signing value; SSM SecureString holds persistent cryptographic keys. Terraform stores only resource metadata/ARNs, never secret-value resources, passwords or refresh handles.

S3 originals/thumbnails/incoming are private with Block Public Access, ownership enforcement, TLS-only policy and SSE-S3. Upload policy fixes key/type/size/checksum/HMAC and expires after five minutes. Actual bytes are decoded and validated before publication. Events pin exact versions, use durable leases and tombstones, and cannot recurse into output prefixes. Returned GET URLs are exact-version, no-store and at most 60 seconds. Presigned URLs are credentials and are never logged.

## Browser and privacy

Use exact HTTPS CORS allowlists and server-side Origin enforcement. Same-site cookie transport uses Secure HttpOnly host cookies and antiforgery; cross-site provider URLs use rotating memory-only bearer credentials. Entra requires a valid JWT plus a bound application session on every protected request. No browser-persisted clinical/token store, public upload directory or fake production principal exists.

Render notes as text. API responses are no-store, no-referrer and nosniff; sensitive paths/bodies/credentials are excluded from logs. The optional static proxy strips queries/cookies/authorization and rewrites clinical deep links to the public index. Provider Blob hosting has limited security-header control, documented in [hosting](STATIC_FRONTEND_DEPLOYMENT.md).

Only synthetic patients/images may be used for this academic demo. Manual patient warnings retain immutable issue/withdrawal history and derived active counts. No automatic warning issuance, arbitrary history cap, patient notification or administrator warning access is added. Warning information, tooth selections, dates, names, filenames and signed URLs never enter analytics. GA4 requires explicit consent and a separately verified property with automatic measurement disabled.

## Operational limits

Current demo choices use provider-managed encryption, short log retention, no PITR, no VPC/NAT/WAF and no paid edge tier. These choices avoid unapproved spend; they are not a claim of medical-data compliance or production disaster recovery. Budgets alert rather than stop charges. Data Protection keys, transaction markers and clinical history must not be automatically expired.

An authorized in-flight request may finish after account deactivation; a previously issued image URL lasts until its short expiry. Administrative password-reset authority is a trust relationship, not cryptographic separation from the recovery operator. Local emulator tests cannot establish real cloud IAM or tenant eligibility.

## Repository and delivery

Never publish .local, .cache, credentials, state/plans, private variable/backend files, generated auth bridge bundles or tool/dependency directories. Locked dependencies and provider checksums are publication candidates. Gitleaks scans a fresh intended-publication snapshot without path exclusions and separately scans ignored runtime evidence with redacted findings. Private expected key/state findings are not public leaks; report only counts/locations. No Git history scan can be claimed before a first commit exists.

Cloud workflows are disabled and require explicit next-phase authorization, reviewed main SHA/digest, protected environments, narrow OIDC identities and a trusted runner. No credentials are requested through chat. Optional Cloudflare activation uses an expiring scoped operator token as a documented third-provider exception; it is not added to Actions. See [public verification summary](../README.md#verification-and-evidence), [CI/CD](CI_CD_PLAN.md) and [public verification summary](../README.md#verification-and-evidence).
