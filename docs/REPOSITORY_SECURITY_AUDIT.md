# Repository and infrastructure security

## Phase 5 current evidence

The public source is now published under explicit Phase 5 authorization. The final release-candidate scan covers 291 files with zero default-rule Gitleaks findings, zero sensitive candidate paths and zero private account-metadata matches; all five provider locks remain included. All published Git history also passed the default-rule scan. Historical counts below describe earlier phases and do not mean the ignored runtime workspace is secret-free.

Protected main requires PR quality/plan checks. Exact immutable repository/environment OIDC trust is configured with separate Azure/AWS plan, maintenance and publisher identities; no permanent cloud credential was added. Actual PR/main plan, apply and publisher OIDC identities passed. The protected main release and post-release zero-change plans succeeded. Twenty IAM simulations denied out-of-scope application-data/secret reads and destructive state/CI actions; these are policy simulation evidence, not runtime impersonation. HMAC metadata and all four state lineages/existing IDs were preserved.

GA4's actual Google-generated payload passed a pre-transmission inspection with synthetic privacy sentinels. Explicit consent, safe root URL, no application/user ID, denied advertising and disabled automatic page views are implemented; logout resets consent. The empty same-origin analytics document is DOM hygiene, not an origin security boundary. Google still receives normal network/browser metadata. The deployed Google request received HTTP 204 with the inspected allowlisted payload; the owner confirmed app_action/action=dashboard_opened in Realtime. Ten live consent/payload checks passed. The deployed 27 public assets match CI hashes. Exact release evidence is in [Phase 5](PHASE_5_VERIFICATION.md). Earlier scanner exceptions remain visible and unchanged.

## Historical Phase 4A audit

The remaining sections preserve the Phase 4A state at the time of that audit; statements about unpublished source, disabled delivery or uninitialized secrets are historical, superseded by Phase 4B/5 above.

Phase 4A final Gitleaks scanning found **zero matches across 274 publication candidates**, zero sensitive candidate paths, and all five Terraform lockfiles included. The separate original-source ignored-runtime scan covered **1,896 text files with 118 redacted matches**; these include private key/state/historical material and hash/metadata patterns, not 118 distinct live secrets. The workspace is not secret-free. [Current evidence](PHASE_4A_VERIFICATION.md) distinguishes this result from the preserved Phase 3C baseline (273 publication files and 215 matches including copied scan trees). No credential or clinical record is copied into this document. There is no commit/push or Git history to scan.

## Publication boundary

The scanner copies the intended Git publication candidates to a fresh private directory, then runs Gitleaks with upstream rules and no source-path suppression. It independently inventories ignored runtime text/state with redacted matches. .local/.cache/.tools/.terraform, credentials, private backend/variables, state/plans, databases, keys, dependency/build/test output and generated bridge JS stay ignored; provider/dependency locks remain included.

Runtime findings are expected to include local TLS/Data Protection keys, old private credential fields, Azure provider-computed state keys and hash false positives. They are not a claim of zero secrets in the workspace. State/backups remain sensitive even when Shared Key authentication is disabled. The existing restricted phase-evidence ACL is retained. No keys, backups, clinical data or history were deleted/rotated to make a scan look clean.

## Dependency and implementation review

npm audit reported zero known vulnerabilities. NuGet direct/transitive audit reported none after explicit patched 10.0.15 Data Protection/cryptography references. Lock files are pinned and Linux RuntimeIdentifiers keep normal locked restore compatible with Lambda packaging. Scanner results cannot prove absence of unknown vulnerabilities.

Sensitive app responses are no-store; exception output omits SDK messages/keys/bodies. Local tests cover owner isolation, role denials, cookie CSRF, exact origins, explicit Microsoft links, JWT validation, token cutoff, renewal replay, distributed store concurrency, SSM key replacement and private image event processing. Actual runtime IAM configuration/SSM key creation and anonymous denials were verified in Phase 4A; authenticated secret access, Entra and Safari workflows remain pending.

## Trivy exceptions, retained visibly

The 18 Phase 3C findings below were individually re-reviewed. Current Trivy 0.77.0 reports **15 findings: 2 high, 3 medium, 10 low**. Moving the public account to AzAPI removed three findings from scanner coverage (public-network critical, frontend logging medium, frontend LRS low); their manual exceptions below remain, and are not reported as remediated. No ignores were added. A zero process exit does not mean a clean configuration.

| Check | Count / severity | Assessment and boundary |
| --- | --- | --- |
| AZU-0012 storage default network allow | 1 critical | Dedicated public Angular static assets must be reachable from browsers. No state, keys, private attachment or patient data can enter this account. The separate state account retains Deny/IP rules. Explicit public-hosting design exception, not an exposed clinical store |
| AWS-0132 S3 customer-managed encryption | 2 high | Existing state and actual image buckets use SSE-S3/AWS-managed keys, TLS and Block Public Access. Encryption exists; dedicated CMK cost was not approved |
| AWS-0024 DynamoDB PITR | 1 medium | Off for the synthetic low-cost demo; deletion protection does not provide recovery from bad writes. No real clinical-data durability claim |
| AZU-0057 storage logging | 2 medium | Diagnostic pipelines for state/public assets not enabled; adds cost and may capture clinical deep-link paths. Review safe logging before any broader use |
| AZU-0060 state CMK | 1 medium | Existing state uses platform-managed encryption and private access; no authorized state-encryption migration |
| AWS-0017 log CMK | 3 low | Provider-managed encryption, seven-day retention, sanitized records |
| AWS-0025 DynamoDB CMK | 1 low | Provider-managed encryption; no paid key |
| AWS-0098 secret CMK | 1 low | Secrets Manager default managed encryption; runtime-only value access |
| AWS-0066 X-Ray | 2 low | Tracing disabled; no extra cost or clinical trace fields |
| AZU-0058 geo-replication | 2 low | LRS for public assets/existing state; no unapproved redundancy upgrade |
| AWS-0089 S3 access logging | 2 low | No extra log bucket/pipeline; private S3 controls remain, actual anonymous S3 403 verified; signed/foreign-owner workflows pending |

These exceptions were accepted for the explicitly authorized synthetic academic provisioning within the stated budget; they do not authorize real clinical use. Enabling paid protections or changing existing state needs separate authorization.

## Delivery boundaries

Cloud workflows and operator tools are gated off. Plans remain private, use exact immutable OIDC subjects and protected environments, and reject delete/replacement/retired resources. The plan/apply workflows share one concurrency group. Main apply takes an exact reviewed digest and uses backend locking; code publishing is a different identity. Runtime permissions boundaries limit future IAM maintenance. CI cannot initialize secret values or passwords.

Cloudflare is optional; only an expiring scoped operator token is contemplated, never a persistent Actions token. Existing nameservers/root/email/state/budgets remain outside mutations. Live Linux execution, IAM denials, tenant consent, GA4 payloads and settled cloud costs and authenticated end-to-end tests remain release gates.

## Phase 4A actual security evidence

Final Gitleaks: **274 publication candidates, zero findings and zero sensitive candidate paths**, with all five provider lockfiles included. Separately, **1896 original ignored runtime text files produced 118 redacted matches**. These include private DP/TLS/state/historical fields and hash/metadata false positives; they are not a count of distinct live secrets. The workspace is not secret-free. An initial final audit recursively copied historical scan snapshots and hit long-path inventory warnings; that evidence is retained. The audit helper now excludes only generated scan copies and uses per-command Git longpaths, without changing Git settings or suppressing publication source paths/rules. The corrected original-source scan has no warnings.

The AzureRM account resource was rejected before apply because its pinned Read unconditionally calls ListKeys and persists computed credentials. Only the new public account now uses AzAPI ARM GET/PUT exporting its web endpoint. Shared Key remains disabled, actual static configuration/upload uses Entra, and new application state contains no secret values. Existing bootstrap state was not rewritten; historical provider keys remain protected/private.

The public `$web` contains only a harmless verification text, not Angular, source maps, account data or clinical files. Exact Azure origin CORS passed; anonymous/invalid-token clinical requests returned 401/no-store, S3 and AWS state returned 403, and Azure state returned 409 with public-access-not-permitted. Runtime IAM policies were read and eight negative action simulations denied state/secret-management/role-management access; simulation is not runtime impersonation evidence.

Secrets Manager has no value/public resource policy. API startup created one Standard SecureString with alias/aws/ssm through the scoped runtime role; the operator read metadata only. Real secret retrieval/key replacement/Entra/clinical image flows remain Phase 4B tests. The automatic API Gateway service-linked role has the provider-defined ops.apigateway.amazonaws.com trust; it is not an application runtime admin grant. Old ten roles are unchanged.

Both saved applies contain only 36 expected additions. No bootstrap apply, deletion/replacement, user-data upload, password initialization, public clinical activation, DNS change or CI activation occurred. Final drift is zero. The URI ownership correction is narrowly documented; no broad lifecycle ignore was introduced. Future CI rejects any AzAPI resource except the exact reviewed Storage account type/address.
