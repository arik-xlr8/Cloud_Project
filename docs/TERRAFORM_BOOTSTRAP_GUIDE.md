# Terraform bootstrap and state runbook

## Current preservation boundary

Phase 4A provisioned the approved application; Phase 4B initialized/published it; Phase 5 added reviewed OIDC/state permissions and verified protected delivery. All four existing state lineages and prior resource IDs remain preserved, with 86 managed objects and zero post-release application drift. Do not rerun bootstrap, migrate state or repeat initialization. [public verification summary](../README.md#verification-and-evidence). Phase 7 authorizes final preparation; deletion remains unauthorized. The phase-specific inventory/serials below are historical snapshots, not current provisioning instructions.

## Historical Phase 3C boundary

Alternative B is locally implemented; no application provisioning/deployment/DNS change is authorized. All F1 attempts remain prohibited. Current evidence and superseding cloud design: [public verification summary](../README.md#verification-and-evidence), [architecture](ARCHITECTURE.md), [next sequence](CLOUD_DEPLOYMENT_PLAN.md). Earlier phase-specific descriptions below remain historical context and cannot authorize a retired resource or action.


**Both bootstraps executed in Phase 3B and preserved through Phase 3B.3.** Azure state: tfstate720a0b85 in tf-state-720a0b85, North Europe; AWS: tf-state-720a0b85, eu-north-1. Original migrations, lock-contention/no-drift checks remain historical evidence. Latest real state pulls confirm the same resources/outputs/lineages; serials Azure bootstrap 8, AWS bootstrap 1, Azure application 4 (was 3 before the final failed UK South attempt). Application state still contains only the existing empty RG; AWS application backend remains uninitialized. All F1 attempts are stopped. [public verification summary](../README.md#verification-and-evidence); [fallback design and DNS plan](FALLBACK_ARCHITECTURE_PLAN.md). Do not rerun this guide as unattended setup, recreate state or migrate it for the proposed fallback.

Private recovery copies are under ignored, access-restricted `.cache/phase3b/recovery/`. Azure migration retained lineage and increased serial 7 to 8. S3 migration preserved all seven resources and outputs but changed lineage and reset serial 8 to 1. Investigation of Terraform 1.17.3 empty-remote initialization explains that behavior; the **post-migration snapshot is authoritative**. Never force-push the older local lineage. Both migrations exited 0 and both subsequent plans showed no changes. [Terraform remote-state implementation](https://raw.githubusercontent.com/hashicorp/terraform/v1.17.3/internal/states/remote/state.go).

Azure's own temporary Blob lease and S3's conditional native lockfile each caused a competing normal plan to fail acquiring the lock. Only the test-owned lease/lock version was released; normal plans then succeeded. No locking was disabled. Anonymous state HEAD checks denied access (Azure 409 public access not permitted, S3 403); state contents were not downloaded anonymously.

## Existing four roots and credentials

| Root | Initial state | Final state key | Scope |
| --- | --- | --- | --- |
| infra/bootstrap/azure | Local, ignored | Blob `tfstate` container / `bootstrap/azure.tfstate` | State RG/account/container, scoped state roles |
| infra/bootstrap/aws | Local, ignored | S3 `bootstrap/aws.tfstate` | State bucket; conditional future OIDC and CI roles |
| infra/azure | Remote backend declared | Blob `appstate` container / `application/azure.tfstate` | Application resources and Entra identities |
| infra/aws | Remote backend declared | S3 `application/aws.tfstate` | Images, Lambda, API, secret metadata and runtime IAM |

Terraform 1.17.3 and the four preserved dependency lock files select AzureRM 5.16.0, AzureAD 3.10.0 and AWS 6.75.0. Source and infrastructure are published; do not rewrite existing state/history. Bootstrap and application roots do not read one another's state; transfer only selected non-secret outputs. State may contain sensitive metadata even when no password resource exists.

Use existing Azure CLI / temporary AWS login locally. Azure provider auto-registration is disabled. Azure Blob authentication uses Entra, never storage keys. S3 uses temporary credentials, encryption, versioning and `use_lockfile=true`; no DynamoDB table. [Azure backend](https://developer.hashicorp.com/terraform/language/backend/azurerm), [S3 backend](https://developer.hashicorp.com/terraform/language/backend/s3).

Bootstrap Azure uses Hot Standard LRS, private containers, TLS 1.2, disabled shared keys, versioning and seven-day soft deletion. Actual firewall is Deny with one verified operator IPv4; trusted Azure services bypass is not public anonymous access. Custom writers can read/write/lease blobs, not delete state. Future CI is limited to appstate; only the operator spans both containers at account scope. CI stays disabled. Phase 3C explicitly implements serialized advisory read-only plans with -lock=false, a privately reviewed change digest and locked application apply under a separate identity. See CI_CD_PLAN.md; the original state lock evidence remains valid. Runtime receives no state access.

S3 state blocks public access, enforces TLS, uses BucketOwnerEnforced ownership, SSE-S3 and versioning. Plan has read on the application key and lockfile operations; the separate apply identity can write that application key; deploy is read-only but not delete it. Both exclude bootstrap state. Lockfile DeleteObject is limited to `.tflock`. Initial operator uses the existing temporary role; no IAM user is created.

## Local validation (safe now)

Run project tools, package-lambda.py and validate-terraform.py. The validator copies only public configuration/locks/tests and artifacts to an isolated ignored directory; remote backends, private variables and state are never copied. Five roots include the optional edge root, which will use a separate application/edge.tfstate key only after new authorization.


## Bootstrap procedure reference — already completed; do not repeat

1. Clear the [public verification summary](../README.md#verification-and-evidence); required provider registration is already complete, recheck account IDs/region/budgets and create ignored `terraform.tfvars` from each root's `.example`. Replace documentation IPs, IDs, suffix and GitHub subject prefix with verified non-secret values. Keep federation false. Do not place a secret in any file.
2. For a new authorized bootstrap only, initialize locally and review separate plans. The equivalent reviewed saved-plan operations completed in Phase 3B; current roots already have remote backend overrides. These examples are not a recovery procedure for the existing resources:

```powershell
terraform -chdir=infra/bootstrap/azure init -backend=false -lockfile=readonly
terraform -chdir=infra/bootstrap/azure plan -out=bootstrap.tfplan
terraform -chdir=infra/bootstrap/azure show bootstrap.tfplan
# Only after review of that exact plan:
terraform -chdir=infra/bootstrap/azure apply bootstrap.tfplan

terraform -chdir=infra/bootstrap/aws init -backend=false -lockfile=readonly
terraform -chdir=infra/bootstrap/aws plan -out=bootstrap.tfplan
terraform -chdir=infra/bootstrap/aws show bootstrap.tfplan
# Only after review of that exact plan:
terraform -chdir=infra/bootstrap/aws apply bootstrap.tfplan
```

3. Wait for scoped RBAC propagation. A permission failure is not permission to enable shared keys or public access. Back up each local state privately outside Git. Restrict local file access; keep state backups separate from public artifacts.
4. Populate ignored `azure.backend.hcl` / `aws.backend.hcl` from the matching bootstrap examples using the outputs. Copy each `backend_override.tf.example` to ignored `backend_override.tf`. Then, with no other Terraform process active:

```powershell
terraform '-chdir=infra/bootstrap/azure' init '-migrate-state' '-backend-config=azure.backend.hcl' '-lockfile=readonly'
terraform '-chdir=infra/bootstrap/aws' init '-migrate-state' '-backend-config=aws.backend.hcl' '-lockfile=readonly'
```

Migration writes cloud state. Compare lineage, serial, every resource and output without displaying state; investigate discrepancies before proceeding. The observed S3 empty-destination lineage transition above must not be mistaken for permission to overwrite a different existing state. Preserve version recovery; never force-copy over an unexpected destination. Quote PowerShell arguments containing backend filenames as above.

5. Populate application backend files from their examples; Azure uses application_container_name=appstate, never the bootstrap container_name=tfstate. Azure local `use_oidc=false`, `use_azuread_auth=true`. Initialize each application root with `init -backend-config=... -lockfile=readonly`. Application state is new; do not migrate bootstrap state into it.
6. Plan/apply Azure application under its separate review, transfer actual output hostname and identity IDs into AWS variables, package Lambdas, then plan/apply AWS. See [deployment order](CLOUD_DEPLOYMENT_PLAN.md). Actual application code deployment remains Phase 4.

## OIDC later

Use the exact immutable repository subject prefix returned by GitHub, ending in `:environment:terraform-plan` for trusted plans and `:ref:refs/heads/main` for deployment. Audiences are AzureADTokenExchange and sts.amazonaws.com respectively. Azure and AWS have separate plan/deploy principals. CI defaults off. AWS reuses an existing same-account GitHub provider when present; do not duplicate or destroy it.

Azure plan adds scoped Reader, Key Vault metadata Reader and Graph Application.Read.All (application metadata only; Graph cannot scope this permission to a single application). Enabling that directory-wide application-metadata exception requires Phase 5 review. Deployment is limited to publishing the existing App Service/Lambda code. CI cannot create RBAC, edit Entra, change IAM or perform unrestricted infrastructure apply. Privileged infrastructure changes remain reviewed operator actions. Add the CI plan/deploy principal IDs to bootstrap state readers/writers only at that stage.

Hosted GitHub runner egress is not automatically trusted by the Azure storage firewall. Approve a suitable trusted egress runner/network design before enabling cloud CI; never open `0.0.0.0/0` to make a job pass. Use one concurrency group per application environment across plan/deploy workflows; do not cancel an in-progress apply. Fork PRs get local checks only. Never run PR-controlled scripts with cloud credentials using `pull_request_target`.

## Recovery and final cleanup

Stop writers first. Inspect state object versions, choose the correct lineage/serial, preserve a private backup, restore the selected version only with authorization, then inspect a refresh-only plan before applying anything. A lease/lock may be force-unlocked only after proving its owning process is gone; never delete a lock to bypass a running deployment. Do not recreate resources blindly or manually edit state. Imports require an inventory and separate review.

Destroy application resources first, bootstrap last. For backend teardown, move bootstrap state to an explicitly configured secure local backend using reviewed migration while remote storage still exists, then use that state to destroy the backend resources. Do not replace the destination with an empty state. Versioned buckets and retained blobs require explicit data-deletion review; force_destroy stays false. See [cleanup](CLOUD_CLEANUP_GUIDE.md). Preserve audit evidence and existing manual budgets.
