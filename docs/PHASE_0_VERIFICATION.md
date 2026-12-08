# Phase 0 verification report

Date: **December 6, 2026, Europe/Istanbul**. Local execution took place approximately 16:10–16:40. This report records observed results, owner-reported prerequisites and pending decisions separately. Repository documentation is English; the owner-facing handoff is Turkish.

## 1. Executive outcome

The authorized local foundation is implemented and tested: standalone Angular status page, .NET 10 health API, reproducible portable tools and dependency locks, meaningful local tests, Linux CI definition, Terraform provider boundaries, and required design/setup/cost/roadmap documentation. No application topic was selected. Phase 1 has not started.

Final clean-install validation completed at approximately **16:38 Europe/Istanbul**: `npm ci` installed 418 packages and audited 419 with zero vulnerabilities; all **15 validator checks passed**, including **10 automated tests** (3 frontend, 5 backend, 2 browser), live health, and four Terraform roots. The no-commit history scan was explicitly skipped, not reported as an executed scan.

**Cloud resources created: no. Cloud resources modified: no. Deployment: no. Git commits: no. Push: no. Secrets detected by completed source scan: none.** No billable cloud operations were executed by this work. Existing account charges and credit balances were not independently inspected, so this does not certify account-wide zero cost.

## 2. Workspace and history inspection

- Confirmed root: the opened `Cloud_Term_Project` directory on the C: drive. Initially it contained only `.git`; no user source, interrupted scaffold or unrelated content existed to overwrite.
- Git was already initialized on unborn `main`; `git log` correctly reported no commits. No nested repository or clone was created.
- Existing origin was already `https://github.com/arik-xlr8/Cloud_Project.git`; it was preserved.
- Initial sandboxed `git ls-remote` failed through the sandbox's unavailable proxy. Permitted read-only network execution succeeded with exit 0 and no refs, including no remote HEAD/branch/tag.
- Public GitHub API metadata reported public visibility, main default branch and creation at `2026-12-06T12:16:14Z`. No repository settings were changed and no pipeline was triggered.

## 3. Files created and modified

There are **77 new project files**, including **12 detailed documents under docs/**. All project source/documentation files are untracked; `.git` configuration/history was not changed. Created groups:

| Location | Contents |
| --- | --- |
| Root | README.md, AGENTS.md, .gitignore, .gitleaks.toml, .editorconfig, .node-version, global.json |
| frontend/ | Angular/TypeScript workspace and public environments; health service/status component; CSS; proxy; lint/test/browser configuration; package.json/package-lock.json |
| backend/ | Solution, API/validated settings/JSON logging/safe exception handler/OpenAPI; integration tests; NuGet package locks |
| functions/aws/ | Explicit NOT STARTED boundary and responsibilities, no fake handler |
| infra/ | Four roots with provider constraints and real lock files; public-placeholder backend examples; incomplete-scope READMEs |
| scripts/ | Portable tool installation/activation; dependency installation; frontend/backend startup; live health smoke; all-check validator; Linux scanner installer |
| tests/ | Real-browser integration and test index |
| .github/workflows/ | Local-quality CI and explanation; cloud deployment deliberately absent |
| docs/ | Architecture, toolchain, security, bootstrap, CI/CD, analytics, traceability, setup, cost estimate, roadmap, contributions and this report |

Ignored `.tools` and `.cache` retain downloaded tools, packages and browser binaries for local reuse. Generated build/test/provider directories are excluded. No tool was installed globally.

## 4. Final dependency versions

| Item | Version |
| --- | --- |
| Angular framework/compiler | 22.3.2 |
| Angular CLI / build | 22.3.0 |
| TypeScript / RxJS / tslib | 6.0.3 / 7.8.2 / 2.8.1 |
| Node / bundled npm | 24.23.0 / 11.21.3 |
| ESLint / angular-eslint / typescript-eslint | 10.16.0 / 22.8.0 / 8.74.0 |
| Vitest / jsdom / Playwright | 4.1.12 / 31.0.1 / 1.65.2 |
| .NET SDK / ASP.NET runtime and packages | 10.0.404 / 10.0.15 |
| xUnit / test SDK / VS runner | 2.9.3 / 17.14.1 / 3.1.5 |
| Terraform | 1.17.3 |
| AzureRM / AzureAD / AWS providers | 5.16.0 / 3.10.0 / 6.75.0 |
| Gitleaks / additional Actionlint check | 8.30.1 / 1.7.12 |

Pins, supported ranges and official sources are in [TOOLCHAIN.md](TOOLCHAIN.md). Future MSAL Angular 6.4.0 / MSAL Browser ^5.31.0 is a compatible proposal only; authentication packages are not installed.

## 5. Toolchain availability

Initially: Git, Node 20.18.0/npm 10.8.2, .NET SDKs 6/7/8/9, Azure CLI 2.93.0, Python 3.12 and winget were present. Terraform, AWS CLI, GitHub CLI and Gitleaks were absent. Initial Node and .NET could not satisfy this project.

Resolved locally: downloaded official Node 24, .NET 10, Terraform and Gitleaks archives into `.tools`, verified SHA256/SHA512 before extraction, and used process-scoped PATH/cache settings. Actionlint was additionally downloaded and checksum-verified under `.tools` for workflow analysis. No global PATH, system installation, account authentication or cloud setting was changed. A .NET first-run attempt to add its local tools path reported failure; later activation explicitly disables that behavior. AWS/GitHub CLIs remain absent and do not block Phase 0.

## 6. Architecture decisions and rationale

- Keep one Angular frontend and one ASP.NET API with an honest process-liveness contract; no database/domain scaffold or Python application.
- Use `/api` same-origin public configuration and a local Angular proxy. Proposed production packaging combines Angular assets and API in one F1 App Service to reduce hosting/CORS complexity; actual F1 region/OS/runtime remains unverified.
- Recommend explicit Cosmos provisioned-throughput free tier, not serverless; availability of the subscription's free-tier slot is pending.
- AWS S3 event processing and authenticated result retrieval provide genuine cross-cloud functionality once implemented. Function behavior is not chosen yet.
- Prefer a short-lived managed-identity/Entra token to an authenticated AWS interface if role/issuer/tenant feasibility is demonstrated. STS federation and managed-store HMAC fallback are evaluated, not silently finalized.
- Four Terraform roots isolate state/bootstrap from app lifecycle. No resources or active backend are configured in Phase 0.
- Local CI has no cloud credentials or deployment permission. Actual OIDC subject must be verified, especially the newer immutable-identity format for this newly created repository.

## 7. Commands actually executed

Equivalent commands are listed without expanding personal paths or download hashes; exact reusable commands are in the checked-in scripts. No command below implies it executed in the cloud.

```powershell
Get-Location
Get-ChildItem -Force
rg --files -g AGENTS.md -g '!node_modules' -g '!.git'
git status --short --branch
git branch -a
git remote -v
git log -5 --oneline
git ls-remote https://github.com/arik-xlr8/Cloud_Project.git
git ls-remote --symref https://github.com/arik-xlr8/Cloud_Project.git HEAD
node --version
npm.cmd --version
dotnet --info
az version
# Official release/registry metadata read with Invoke-RestMethod / npm view.
# Official Action tag commits read with git ls-remote.
./scripts/Install-LocalTools.ps1
. ./scripts/Use-LocalTools.ps1
npm.cmd --prefix frontend install --no-fund
dotnet restore backend/CloudProject.slnx
./scripts/Install-Dependencies.ps1
npm.cmd --prefix frontend run lint
npm.cmd --prefix frontend run build
npm.cmd --prefix frontend test
dotnet build backend/CloudProject.slnx --no-restore
dotnet test backend/CloudProject.slnx --no-build --no-restore
dotnet restore backend/CloudProject.slnx --locked-mode
dotnet build backend/CloudProject.slnx -c Release --no-restore
dotnet test backend/CloudProject.slnx -c Release --no-build --no-restore
# npx playwright install chromium executed from frontend/.
./scripts/Test-Health.ps1
npm.cmd --prefix frontend run test:e2e
terraform fmt -recursive infra
terraform fmt -check -recursive infra
# The following executed for each of the four roots:
terraform -chdir=infra/azure init -backend=false -input=false
terraform -chdir=infra/azure providers lock -platform=windows_amd64 -platform=linux_amd64
terraform -chdir=infra/azure validate
./scripts/Validate.ps1
npm.cmd --prefix frontend audit --json
npm.cmd --prefix frontend audit fix --ignore-scripts --no-fund
npm.cmd --prefix frontend audit --omit=dev
npm.cmd --prefix frontend audit
gitleaks dir . --redact --no-banner --config .gitleaks.toml
./.tools/actionlint/actionlint.exe -shellcheck= -pyflakes= .github/workflows/ci.yml
git check-ignore .env infra/azure/terraform.tfstate infra/aws/example.tfvars
git check-ignore infra/azure/.terraform.lock.hcl
```

The validator's subsequent init uses `-lockfile=readonly`. Commands run within scripts include the actual Release DLL on loopback port 5081 and Playwright-owned API/frontend servers on 5080/4200. Those child processes are stopped by their owning scripts/tests.

## 8. Actual frontend results

Final Angular 22 lint: **PASS**, no findings. Production build: **PASS**, initial bundle **134.27 kB**, estimated transfer **40.08 kB**. Vitest: **3 passed, 0 failed** in one file:

1. Loading state transitions to connected only for the expected contract.
2. HTTP failure shows unavailable; retry recovers.
3. Malformed JSON contract is not reported as connected.

Installation/restoration succeeded. package-lock.json records exact versions. The initially selected Angular 21 passed functional tests but was replaced after dependency audit findings; final results above are from Angular 22.

## 9. Actual backend results

Locked restore: **PASS**. Debug and Release builds: **PASS**, **0 warnings / 0 errors**. xUnit integration suite: **5 passed, 0 failed, 0 skipped**:

1. Health returns HTTP 200, JSON contract and no-store without cloud claims.
2. Unknown API path returns 404.
3. Development OpenAPI is available.
4. Production OpenAPI is not exposed.
5. Invalid required application configuration prevents startup.

No Azure/AWS credentials or local database were required. The public health route is not proof of Entra authentication or cloud health.

## 10. Live health and frontend/backend connectivity

Live Release backend on loopback port 5081: **PASS**, `GET /api/health` returned:

```json
{"status":"healthy","service":"cloud-project-api","version":"1"}
```

Playwright Chromium: **2 passed, 0 failed**. The first test starts actual .NET and Angular processes, observes the real proxied HTTP 200 with the exact JSON, checks Connected in the rendered UI and verifies no horizontal overflow at 375px width. It does not mock successful backend responses. The second deliberately aborts the browser request, checks the unavailable state, removes the interception, retries and observes real success.

This verifies local browser-to-Angular-proxy-to-API communication. It does not verify deployed HTTPS, Entra, Cosmos, AWS or GA4. Production combined-host packaging is only prepared, not deployed.

## 11. Terraform and workflow verification

Terraform formatting: **PASS**. Credential-free `init -backend=false` and `validate`: **4/4 roots passed**. Signed provider packages and Windows/Linux hashes were recorded in four lock files. Later read-only-lock initialization also passed.

These roots contain only provider version declarations. A valid empty resource boundary is not a completed module or proof of infrastructure. No cloud authentication, plan, apply, destroy, import, state migration or provider resource operation occurred.

Actionlint 1.7.12: **PASS**, no diagnostics, shellcheck and pyflakes integration disabled because this check was on Windows. This checks workflow YAML/expressions and action usage, not actual GitHub execution. Internal documentation links: **PASS**, no missing local targets. No remote CI run took place. Cloud plan/deploy workflows are absent.

## 12. Security verification and resolved issues

Gitleaks working-source scan: **PASS, no leaks detected**. History scan is explicitly skipped because HEAD has no commit; no history exists to scan. Current generated/vendor directories are excluded; this is not a guarantee against every possible secret format. No sensitive existing source was found during the initial empty-workspace inspection.

Git ignore checks confirmed credentials/environment files, node_modules, local tools/cache, .NET output, Terraform state, tfvars and plans are excluded. `git check-ignore` returns 1 for `.terraform.lock.hcl`, confirming dependency locks are retained. No secret values or credentials were requested, printed or committed.

Dependency audit: initial Angular 21 development dependency tree had **14 affected packages (13 moderate, 1 high)**; production audit had zero. Non-breaking audit fix did not resolve the developer chain. Final Angular 22 installation/full `npm audit`: **0 vulnerabilities**, including development dependencies, with no forced overrides. CI/validator now gate high-severity dependency findings.

Resolved execution issues: sandbox child-process restriction caused initial `spawn EPERM` frontend build/test failures and a .NET build failure; permitted local execution passed. A build attempted before restore had NETSDK1004 and was rerun after restore. Gitleaks archive extraction initially stopped because PowerShell returned checksum data as bytes; decoded correctly, hash matched and extraction succeeded. The first full validator incorrectly treated empty Git history as a terminating PowerShell error; changed to quiet HEAD detection and the full validator subsequently passed. Initial optional Python/Node YAML parser attempts were unavailable; the later Actionlint check supersedes those failed parser attempts.

## 13. Estimated costs and account limits

Illustrative tiny monthly footprint: **about USD 0.8–1.6 gross**, subject to the assumptions in [COST_ESTIMATE.md](COST_ESTIMATE.md), with a USD 5/provider contingency/alert and USD 30 course ceiling. This is not a quote or verified bill. F1/Cosmos free-tier availability is essential; Azure credits are not assumed. AWS USD 100 credit/June 6, 2027 expiry and both USD 5 budgets are owner-reported. Free Plan service/IAM/OIDC eligibility remains unverified. No account plan was upgraded, no budget duplicated, and no paid replacement provisioned.

Gross service consumption, credit offset and out-of-pocket cash must be shown separately in later billing evidence. Budget alerts do not enforce a spending cap. Current account spend and prior assignment charges were not checked.

## 14. Official requirements traceability

[REQUIREMENTS_TRACEABILITY.md](REQUIREMENTS_TRACEABILITY.md) maps all 11 mandatory criteria plus cost controls, deliverables and video requirements to source, status, remaining work and evidence. Local frontend/API are VERIFIED only within Phase 0. Infrastructure/CI/secret-management boundaries are SCAFFOLDED. Database, events, private cloud objects, authentication and analytics are NOT STARTED. No cloud-dependent criterion is falsely marked verified.

## 15. Remaining risks and blockers

- No remaining local build/test/toolchain blocker after using the included portable tools.
- AWS CLI is absent; Azure/AWS sign-in and account eligibility/permission checks are pending for later phases.
- F1 regional OS/runtime/quota and unused Cosmos free-tier slot are not verified. If unavailable, seek an approved alternative; never silently upgrade.
- Entra app-registration/consent rights are unknown despite subscription ownership.
- Cross-cloud token design and exact GitHub OIDC subject must be proven before identity resources or trust policies are finalized.
- Linux CI, cloud resources, protected application endpoints, combined-host deployment, GA4 and real costs remain unverified.
- Public package/advisory/pricing data can change; locks and checks provide a dated snapshot, not permanent assurance.
- Tests use local HTTP only. Production hosting/authentication policies and error-handling behavior beyond the tested contracts need further tests with the approved application.

## 16. Exact remaining manual actions

For local review: `./scripts/Start-Backend.ps1` and `./scripts/Start-Frontend.ps1` in separate terminals; open `http://127.0.0.1:4200`. For a fresh environment: `./scripts/Install-LocalTools.ps1`, then `./scripts/Install-Dependencies.ps1` and `./scripts/Validate.ps1`.

For later phases: approve Phase 1; verify existing budgets, Azure credit/free-tier/runtime and AWS service/identity eligibility; approve AWS CLI installation if needed; sign in using approved temporary sessions; verify Entra directory permissions; review actual infrastructure and authorize bootstrap; configure exact protected OIDC trust only in Phase 5; create GA4 after topic/URL approval; add real cost/video/contribution evidence and approve cleanup. Exact commands and timing are in [MANUAL_SETUP.md](MANUAL_SETUP.md). None of these cloud actions was executed in Phase 0.

## 17. Final Git state

Branch: unborn `main`, no commits. Origin: `https://github.com/arik-xlr8/Cloud_Project.git` for fetch and push. All created project files remain untracked and unstaged. No commit, push, merge, nested clone, remote pipeline, Git-history rewrite or remote-setting mutation occurred. Tool/cache/build outputs are ignored and provider locks remain trackable.

## 18. Proposed Phase 1 scope and stopping point

Only after explicit approval: select one small application topic, define record/file/user-ownership requirements, one meaningful event-processing task and GA4 event, acceptance tests and upload/cost limits; review the pending hosting/security decisions. Do not implement Phase 1 or provision cloud resources as part of this handoff.
