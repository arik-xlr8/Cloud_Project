# Cloud account readiness

Current Phase 5 evidence: existing administrator/HMAC preserved, Angular and real AWS/Entra flows verified, protected Azure/AWS OIDC release and GA4 ingestion verified. Four state lineages/prior IDs are preserved; current managed count is 86. [Current report](PHASE_5_VERIFICATION.md). Billing/account credits below are the historical Phase 4A observation, not newly measured balances. Phase 6 remains unauthorized.

## Historical Phase 4A readiness

Verified December 8, 2026 (Europe/Istanbul). Read-only preflight was followed by the owner's explicitly authorized inspected application plans. [Complete evidence](PHASE_4A_VERIFICATION.md).

| Observation | Actual scope and limit |
| --- | --- |
| Azure | Cloud-Homework Enabled/default; same subscription/tenant; no account upgrade |
| AWS | Existing temporary AccountFullAccessRole browser login; eu-north-1; native Terraform AWS 6.75 authentication passed |
| Azure providers | AzureRM 5.16/AzureAD 3.10 read-only probes passed; actual AzAPI 2.14/Entra/static website operations succeeded |
| Allocation | North Europe Standard_LRS StorageV2, Entra and approved Stockholm services actually created; list/simulation alone was not used as proof |
| State | Azure bootstrap 6/serial 8 and AWS bootstrap 7/serial 1 unchanged; Azure app 10/serial 7 with existing RG/lineage; AWS app 27/serial 3 with unique lineage/key |
| Current footprint | 50 Terraform objects, plus one runtime Standard SSM SecureString and automatic API Gateway service-linked role; original 10 unrelated IAM roles unchanged |
| AWS Free Plan | FREE ACTIVE; credits 120 -> 140 -> 160 USD during observations; Lambda/DynamoDB reward activities completed; expiry June 6, 2027 13:00:59 UTC |
| Budgets/billing | Monthly USD 5 each, displayed actual 0; Azure four/AWS three notifications unchanged. Azure annual USD 25 shows 3.6457857 account cost, not project-attributed. Cost Explorer has estimated days without service rows; billing is delayed |
| Lambda limit | Account concurrency 10; functions use unreserved capacity, no reserved/provisioned allocation |
| Keyless frontend | Real OAuth static configuration/write/read, no shared key/SAS; account managed through ARM to avoid computed keys in new state |
| Authentication readiness | Correct Entra registrations/scopes; empty user directory/HMAC value; SSM key created by API; real login and cross-instance key recovery pending |
| GitHub | Public repository/main/immutable subject verified read-only; workflow protection/runner/OIDC activation unverified and deferred |
| Custom DNS | Prior authoritative Cloudflare/Hostinger-only limitation unchanged; no DNS or domain infrastructure actions |

Private states, identifiers, raw plans and account evidence remain under the restricted ignored phase cache. New application state contains no secret values. Historical private bootstrap state may contain provider-computed keys; its preserved access protections remain necessary.

`Test-TerraformAuthentication.ps1 -EvidenceDirectory .cache/<private-phase>/auth` provides data-source-only probes. Native browser credentials worked; credential_process was not needed. Never export credentials into logs or create permanent keys. Azure resource provider registration remained `none` in Terraform; no new registration was necessary.

At this historical snapshot, remaining gates were Phase 4B account/HMAC initialization, Angular publication, real Entra/Safari/persistence/event/cost tests, and Phase 5 protected OIDC execution. Optional custom-domain access and GA4 evidence remain separate. F1/Cosmos are retired; no additional quota request is approved.
