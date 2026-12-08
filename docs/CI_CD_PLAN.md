## Phase 4A update

## Final academic trigger audit — December 9, 2026

`ci.yml` runs on pull requests and pushes to main. `cloud-plan.yml` runs on same-repository pull requests or manual dispatch behind its environment gate. `cloud-deploy.yml` has **only `workflow_dispatch`**, and the successful real release run also records that event. A merge does not automatically deploy. PR checks/plans and actual OIDC release are verified; the official merge-triggered delivery portion remains unmet. No workflow trigger or security control was changed during documentation preparation.


[public verification summary](../README.md#verification-and-evidence) completed controlled infrastructure provisioning: 36 new Terraform objects, prior 14 preserved, both application drift plans clean. Azure account management uses pinned AzAPI 2.14 alongside AzureRM 5.16/AzureAD 3.10; AWS remains 6.75. Five roots/17 infrastructure tests pass. Phase 4B initialized the existing administrator/HMAC and published Angular. Phase 5 verified protected OIDC plan/apply/publish delivery; neither initialization was repeated.

# CI/CD and OIDC implementation

Phase 5 is now authorized. The three workflows retain separate quality, read-only plan and approved main release paths. GitHub protected environments and cloud OIDC identities have been created; actual execution evidence is recorded in [public verification summary](../README.md#verification-and-evidence). No permanent cloud credential is added.

| Workflow | Trigger and present gate | Identity |
| --- | --- | --- |
| ci.yml | PR/main and reusable call; local quality only | contents:read; no cloud credentials |
| cloud-plan.yml | Same-repository trusted PR or manual; CLOUD_PLAN_ENABLED must be true | Protected terraform-plan; temporary Azure/AWS OIDC |
| cloud-deploy.yml | Manual on exact approved main SHA; activate=true and CLOUD_DEPLOY_ENABLED=true; quality must pass | Separate protected infrastructure and code-publishing OIDC jobs |

Actions are pinned to reviewed commit SHAs. The cloud scripts independently fail closed when activation variables are absent. No `pull_request_target`, fork code with credentials, permanent AWS keys, Azure storage key/SAS or persistent deployment token is used.

## Trust and role separation

Exact immutable subject prefixes use the privately verified owner/repository numeric IDs, supplied as `OIDC_SUBJECT_PREFIX`. The environment suffixes are `terraform-plan`, `production-infrastructure`, and `production-deployment`. Azure audience is `api://AzureADTokenExchange`; AWS audience is `sts.amazonaws.com`. No wildcard branch/repository trust.

Azure plan/apply/deploy are separate applications. Plan has project Reader and Graph Application.Read.All (directory-wide application metadata read, documented scope limit). Apply has owned-application Graph maintenance and a narrow existing frontend storage configuration role; it cannot grant RBAC/Graph permissions or change federation. A stable owner object ID avoids ownership drifting with the current caller. Publisher has only the public $web Blob data role plus metadata/state read.

AWS plan reads metadata and application state; apply maintains only project runtime resources and roles bounded by a project permissions boundary; publishing updates the two Lambda functions. Runtime roles cannot read Terraform state. Initial privileged provisioning, federation/grants, boundary attachment and future changes outside these roles remain explicitly reviewed owner operations. Apply cannot silently delete/replace resources: the workflow rejects any delete action.

Existing Azure state firewall is preserved. Authenticated jobs use a trusted self-hosted Linux runner with approved egress, label `tooth-fairy-trusted`, Python, Azure/AWS CLIs and project tools. The [container recipe](../scripts/ci-runner.Dockerfile) pins the runner base and CLI versions, includes Linux ZIP packaging and sets a writable .NET installation path. Do not run untrusted PRs on that runner or widen the state firewall to public hosted-runner address ranges. Required reviewers and main/trusted-branch restrictions are configured. Each reviewed trusted PR needs an exact `refs/pull/<number>/merge` deployment branch rule, as configured for PR #1; a head-branch rule alone is insufficient. Provision a fresh one-job trusted runner for each future cloud job; no always-on runner service is installed. The disposable local container has no host workspace, cloud credentials or Docker socket mounted. Each JIT runner accepts one trusted job and is then removed after private evidence is recovered. In this single-owner repository, owner self-review is explicitly allowed; independent two-person approval is not claimed.

## Plans, review and deployment

`cloud-ci.py` supports only application Azure/AWS roots; no bootstrap, edge, DNS or destroy. Plan uses read-only backend access with `-lock=false`, serialized cloud-workflow concurrency and no state write. This is an explicit Phase 3C revision of the older proposal: Blob Reader cannot acquire a write lease. A plan is advisory; any concurrent state change invalidates it.

Raw state, binary plans and review JSON stay in the protected runner's private cache, never public artifacts/PR comments. The owner reviews those private changes and the exact commit. The script emits a digest over resource/output changes and commit. The main infrastructure job recomputes the plans; the approved digest/commit must match, and Terraform applies those saved plans **with normal locking**. Any drift, unknown-value difference, delete/replacement or retired F1/Cosmos resource aborts. No plan or apply was executed against application cloud resources in Phase 3C.

After infrastructure, a different publishing identity builds the reviewed commit, uploads two .NET ZIPs, publishes public Angular assets with Entra `--auth-mode login` and runs read-only HTTPS/anonymous-denial smoke tests. Static index goes last; existing hashed chunks are retained. Infrastructure Terraform also tracks ZIP hashes; inspect code drift on subsequent plans rather than ignoring it.

Activation configuration includes subscription/tenant/account IDs, stable project suffix, exact OIDC subject prefix, stable app owner, existing state locations, three Azure client IDs, three AWS role ARNs, runtime boundary ARN and optional custom-domain/GA4 public settings. All are non-secret metadata; tokens are minted only during approved jobs. Set custom-domain flags only after certificate/DNS verification. Secrets Manager values and passwords are initialized by the separately guarded local operator utility, never CI/Terraform.

Local actionlint, builds/tests, schema/mocks and secret scans remain distinct from real cloud evidence. Phase 5 verified actual Azure/AWS plan, apply and publisher OIDC identities; protected PR/main plans; exact-digest locked application apply; Linux runner execution; Angular/Lambda publication; public smoke tests; and a post-release zero-change plan. Twenty IAM policy simulations verified the named denials without claiming runtime impersonation. Live rollback demonstration remains open. The deployed application commit is `4b12440cb976e57271f675d68647a73af715df3d`; documentation-only commits are not automatically deployed. See [deployment sequence](CLOUD_DEPLOYMENT_PLAN.md) and [state bootstrap](TERRAFORM_BOOTSTRAP_GUIDE.md).
