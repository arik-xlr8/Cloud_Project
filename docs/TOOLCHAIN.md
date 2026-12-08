## Phase 4A update

[public verification summary](../README.md#verification-and-evidence) completed controlled infrastructure provisioning: 36 new Terraform objects, prior 14 preserved, both application drift plans clean. Azure account management uses pinned AzAPI 2.14 alongside AzureRM 5.16/AzureAD 3.10; AWS remains 6.75. Five roots/17 infrastructure tests pass. Phase 4B completed initialization and Angular publication; Phase 5 verified real Azure/AWS OIDC plan/apply/publish execution and GA4 ingestion. Phase 6 remains unauthorized. Earlier phase descriptions below do not authorize repeating bootstrap/provisioning.

# Toolchain and compatibility

Local pins established December 6 and cloud tooling rechecked December 7, 2026 in Phase 3A. These are reproducible pins, not a promise to track latest indefinitely. Revalidate runtime and security patches immediately before deployment.

| Item | Baseline / resolution | Evidence and limitation |
| --- | --- | --- |
| Node.js | 24.23.0 portable; npm 11.21.3 bundled | Node official release metadata + SHA256; system Node 20.18.0 is incompatible |
| Angular | Framework/compiler 22.3.2; CLI/build 22.3.0 | Stable 22 release line; see final verification for actual checks |
| TypeScript / RxJS | 6.0.3 / 7.8.2 | Within Angular 22 supported ranges |
| ESLint | 10.16.0; @eslint/js 10.0.1 | Compatible angular-eslint 22.8.0, typescript-eslint 8.74.0 |
| Frontend tests | Vitest 4.1.12; jsdom 31.0.1 | Angular build requires Vitest ^4.0.8; tests passed |
| Browser tests | Playwright 1.65.2 | Chromium downloaded under project cache; real API tests passed |
| .NET SDK / runtime | 10.0.404 / 10.0.15 portable | Official .NET 10 release metadata + SHA512; net10.0 builds/tests passed |
| ASP.NET packages | OpenApi and Mvc.Testing 10.0.15 | NuGet lock files produced and locked restore verified |
| Backend tests | Microsoft.NET.Test.Sdk 17.14.1, xUnit 2.9.3, VS runner 3.1.5 | Actual .NET 10 integration test execution |
| Terraform | 1.17.3; constraint >=1.17.3,<1.18.0 | Supports S3 native lockfiles; local CLI verified |
| Providers | AzureRM 5.16.0; AzureAD 3.10.0; AWS 6.75.0 | Registry versions, signed packages and five validated roots; Linux/Windows lock hashes |
| Secret scanning | Gitleaks 8.30.1 | Verified release archive; default rule set extended only for generated artifacts |
| Azure CLI | System 2.93.0 | Existing CLI and Terraform AzureRM/AzureAD authentication verified read-only |
| AWS CLI / GitHub access | AWS CLI 2.43.3; existing Git credential helper | Browser temporary login and native Terraform AWS provider probe passed; GitHub read API/git inspection succeeded without requiring gh |
| Infrastructure scan | Trivy 0.77.0, project-local | Official checksum verified; 18 documented findings; see the current audit for explicit public-asset/managed-key exceptions |
| MSAL Browser | 5.31.0, direct Angular service | Installed; memory-only PKCE popup with dedicated bridge bundle |
| Lambda | dotnet10 / Linux x64, AWS hosting 2.2.1, Lambda.Tools 7.0.0 | Two real .NET ZIPs; local SDK transport verified, actual AWS invocation pending |
| Retired App Service | No further F1 attempts | No F1 resources in pending application configuration |

Angular 22 is the final stable baseline compatible with MSAL Angular v6. It requires Node ^22.22.3, ^24.15 or ^26 and TypeScript >=6.0,<6.1. The portable Node 24.23.0 satisfies this range. [Angular compatibility](https://angular.dev/reference/versions), [MSAL support](https://github.com/AzureAD/microsoft-authentication-library-for-js/blob/dev/lib/msal-angular/README.md).

The initial Angular 21 baseline passed functional tests but a clean install exposed 14 development dependency audit findings (13 moderate, 1 high), including the CLI's archive/glob chain. A non-breaking `npm audit fix --ignore-scripts` did not resolve them. The final supported Angular 22 baseline was selected explicitly to address these findings, with no forced transitive overrides or change to the owner's technology stack. See [public verification summary](../README.md#verification-and-evidence) for final audit results. ESLint 9 was also replaced by supported ESLint 10 after a deprecation notice.

Tool archives came from [Node releases](https://nodejs.org/dist/), [.NET release metadata](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json), [Terraform releases](https://releases.hashicorp.com/terraform/) and [Gitleaks releases](https://github.com/gitleaks/gitleaks/releases). Dependency lock files retain exact transitive versions. npm's notice about optional native install scripts did not block lint, build, or tests; no global npm install or script-policy change was made.

The [.NET App Service guide](https://learn.microsoft.com/en-us/azure/app-service/quickstart-dotnetcore) documents .NET 10. Run `az webapp list-runtimes --os linux` (or `--os windows`) after approved CLI authentication and confirm F1 availability in the chosen region. If a compatible built-in runtime is unavailable, propose a self-contained .NET 10 deployment on the same F1 OS and check size/quota first; otherwise stop for an approved hosting alternative. Never silently select B1 or change runtime.

The [Lambda runtime list](https://docs.aws.amazon.com/lambda/latest/dg/lambda-runtimes.html) includes Node 24 and .NET 10. Include AWS SDK modules explicitly in future Lambda artifacts. Terraform provider docs: [AzureRM](https://registry.terraform.io/providers/hashicorp/azurerm/latest/docs), [AzureAD](https://registry.terraform.io/providers/hashicorp/azuread/latest/docs), [AWS](https://registry.terraform.io/providers/hashicorp/aws/latest/docs). Validation here exercises provider schemas only, not resource compatibility or permissions.

## Missing prerequisites and exact corrective actions

The system SDKs (6.0.412, 7.0.306, 8.0.411 and 9.0.301) cannot build this net10.0 project. Use the included local tools:

```powershell
./scripts/Install-LocalTools.ps1
. ./scripts/Use-LocalTools.ps1
node --version
dotnet --version
terraform version
gitleaks version
./scripts/Install-Dependencies.ps1
```

These commands do not modify the global PATH or global installations. If PowerShell execution policy blocks scripts, the owner can use a process-scoped launch: `powershell -NoProfile -ExecutionPolicy Bypass -File ./scripts/Install-LocalTools.ps1`; do not change machine policy. Project-local caches are disposable but intentionally retained after verification.

AWS CLI is not installed. If the owner later approves a system installation: `winget install --id Amazon.AWSCLI --exact`. Optional GitHub CLI: `winget install --id GitHub.cli --exact`. Neither command was run. Optional global alternatives, also not run and requiring approval: `winget install --id OpenJS.NodeJS.LTS --exact`, `winget install --id Microsoft.DotNet.SDK.10 --exact`, `winget install --id Hashicorp.Terraform --exact`. Prefer pinned local tools for this repository.

GitHub Actions run on Ubuntu 24.04 with immutable commits for checkout v6, setup-node v6, setup-dotnet v5 and setup-terraform v3; tags were resolved using `git ls-remote`. Node/.NET/Terraform input versions match local pins. Linux execution has not occurred; only local Windows checks have run.

## Phase 3C additions

Cloudflare provider 5.30.0; DynamoDB Local 3.3.2 with Java 17+ and pinned SHA256; AWS SDK v4 package versions are exact in project lockfiles. RuntimeIdentifiers=linux-x64 keeps normal locked restore compatible with Lambda packaging. DataProtection/cryptography dependencies are pinned to patched 10.0.15. All tools remain project-local; no Docker daemon was started. Linux ELF/package checks are not a real Linux Lambda execution test.
