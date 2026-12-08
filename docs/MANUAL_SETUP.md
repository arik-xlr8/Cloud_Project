# Manual setup and remaining owner actions

Phase 4A infrastructure is complete. **The administrator initialization blocker is CLOSED.** On December 8, 2026 the owner confirmed successful initialization with the Turkish username `<owner-admin>`. The subsequent read-only preflight found exactly one user record and the same HMAC secret version/stages as before. Neither initialization was rerun. Phase 4B frontend publication is explicitly authorized and the Angular application is now published. [public verification summary](../README.md#verification-and-evidence), [next sequence](CLOUD_DEPLOYMENT_PLAN.md).

| Manual item | Reason and boundary |
| --- | --- |
| Account enrollment/browser login | Existing temporary sessions only; no permanent AWS keys |
| Existing USD 5 budgets | Preserved manual alerts, not spending caps; no duplicates |
| Remote state | Already initialized; preserve existing four keys/lineages, do not re-bootstrap |
| Entra | Existing Administrator explicitly linked; actual Microsoft login, bound session, refresh and logout verified; future users link their own identities |
| HMAC and strong initial admin | Completed; preserve both, never rerun initialization or retrieve the HMAC value |
| Orthodontist account | Created by authenticated Administrator after authorized UI publication; strong new temporary password and forced change |
| DNS/domain | Deferred; Cloudflare is authoritative, owner has Hostinger only; no root/email/nameserver changes |
| GitHub environments/runner/OIDC | Phase 5 VERIFIED; separate plan/apply/publish identities, protected environments, one-job trusted runner; future jobs need a fresh runner |
| GA4 | Phase 5 VERIFIED: actual Google HTTP 204 and owner-confirmed Realtime event; explicit consent and automatic-measurement restrictions retained |

## Phase 4B: administrator initialization resolved

The ignored, access-restricted `.cache/phase3b/phase4a/operator-config.json` is already prepared from real Terraform outputs. It contains public resource identifiers and account/project guards, **no secret values**. Preserve its permissions; do not commit it. Inspect resource metadata/current identities first. If the temporary browser session expires, the owner renews it through the normal CLI browser login; no password/token is pasted into chat.

The owner already completed the corrected interactive Release operator procedure. Its successful terminal result was `Approved initialization completed; no credential or key value was printed.` The obsolete retry command has been removed to prevent accidental reinitialization. **Do not run `initialize-admin` or `initialize-secret` again.** Subsequent checks use the existing account through normal HTTPS authentication; the owner's password is entered only into the application's password field, never chat, scripts, CLI arguments or transcripts.

The operator now reports a fixed stage and allowlisted error category. `VALIDATION/password_mismatch`, `VALIDATION/weak_password` and `VALIDATION/invalid_username` identify input failures before any DynamoDB write. Password policy remains 12–128 characters with upper/lowercase, a digit and a non-whitespace symbol, excluding the username under Turkish case normalization. Turkish usernames, including dotless i, remain supported. Overlength hidden input is rejected instead of silently truncated. `CLOUD/...` distinguishes AWS errors without messages, request payloads, tokens or credentials. A write-stage cloud error can have an unknown outcome: inspect state before another retry. `GUARD/already_initialized` means stop and verify the existing account; never delete it to rerun bootstrap.

The initial tool discarded the exception. The owner's subsequent diagnostic isolated `AdministratorInput / VALIDATION/invalid_username` before password validation or DynamoDB writes. Earlier read-only CLI and same-SDK checks passed for the approved account/configuration and actual DynamoDB table; a strongly consistent directory query found no user, partial row, transaction marker or lease. IAM simulation with region and HTTPS context allowed the required actions; simulation is not a live write test. That private evidence remains under `.cache/phase3b/phase4b-admin/`.

### Windows Unicode console correction

The same failure was reproduced with synthetic Windows console input on the installed .NET runtime: with CP 65001, the original `Console.ReadLine()` byte path returned NUL in place of Turkish letters (`arık` became `ar\0k`), correctly triggering `invalid_username`. Merely setting UTF-8 did not fix that console-host behavior. Legacy CP 437/850 could also substitute letters while leaving an apparently valid, different username. No real username/password contents were captured to diagnose this.

The operator now selects `Encoding.Unicode` for interactive Windows input/output, which makes .NET use `ReadConsoleW` / `WriteConsoleW` and avoids code-page conversion. Redirected streams and non-Windows terminals use strict UTF-8. The previous encodings are restored at scope exit. Username/display-name validation happens before hidden password entry. This follows the [.NET Windows console implementation](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Console/src/System/ConsolePal.Windows.cs) and [Microsoft's Unicode console guidance](https://learn.microsoft.com/en-us/windows/console/console-code-pages). Do not use `chcp 65001` as the repair.

No ASCII restriction, transliteration, invalid-character stripping or username-index migration was introduced. Existing NFC + Turkish casing rules remain authoritative: `I` maps to `ı`, `İ` maps to `i`, and these two identity keys remain distinct. Controls, NUL, replacement characters and forbidden punctuation remain rejected. Browser forms already preserve Unicode and have no ASCII-only regex.

Focused verification passed: 67 backend/operator tests, 12 login/admin-form tests, and all 30 fixed native-console username cases (six names across CP 437, 850, 857, 1254 and 65001). Native checks also cover display-name input, hidden Unicode key input and encoding restoration. Exact requested names: `arık`, `gözler`, `çağrı`, `ışık`, `şükrü`, `özge`. Tests cover HTTP create/edit/login, NFC/NFD equivalence, Turkish casing, persistent DynamoDB Local lookup and concurrent duplicate rejection. Release operator build has zero warnings/errors. No cloud command or deployment was used for the correction itself; the existing HMAC secret is untouched. The owner subsequently confirmed successful administrator creation. These focused suites were not rerun merely to close the blocker.

Reproduce only these focused checks:

```powershell
. ./scripts/Use-LocalTools.ps1
dotnet test backend/CloudProject.Api.Tests/CloudProject.Api.Tests.csproj -c Release --no-restore --filter 'FullyQualifiedName~ProductionInitialization|FullyQualifiedName~OperatorInitialization|FullyQualifiedName~TurkishUsername' -m:1 -nodeReuse:false -p:UseSharedCompilation=false
./scripts/Test-OperatorConsole.ps1
npm --prefix frontend test -- --include=src/app/auth/turkish-username.spec.ts
```

Private verification artifacts for this correction are in `.cache/phase3b/phase4b-username/`; they contain synthetic cases and test results only.

## Authentication activation and account linking

1. Administrator and HMAC initialization are complete; preserve both. SSM already contains one Standard SecureString created by API startup; do not replace/delete it. Actual sign-in verification is recorded separately from initialization in the Phase 4B report.
2. Angular is published with actual API `https://b92jhrmo4d.execute-api.eu-north-1.amazonaws.com`, real Entra IDs from Terraform and frontend origin `https://tfweb720a0b85.z16.web.core.windows.net`. Public runtime config selects **bearer**, never persistent browser tokens; backend cookie origins remain empty. The static auth bridge URI is already registered. GA4 is configured under Phase 5 approval; collection remains disabled until explicit per-load user consent and a subsequent allowlisted action.
3. Log in as the strong Administrator and verify clinical 403 separation. Create an Orthodontist through the existing admin UI with an owner-approved name and a strong new temporary password. Deliver it privately, not through source/chat/logs, and change it at first sign-in. Never import the local SQLite/account database.
4. The account owner supplies recent password proof in Settings and explicitly selects the Microsoft identity to link; this is supported for both Administrator and Orthodontist accounts. **The "Microsoft hesabı → Mevcut şifre" field requires the Tooth Fairy application password. The Microsoft password belongs only in Microsoft's own popup.** The first live linking attempt failed this application-password check because the owner entered the Microsoft password; no password reset or security change is required. Tenant/object identity maps to the existing internal account; email is not a linking key. If tenant consent blocks the delegated scope, the owner reviews only this app's `access_as_user` consent in Entra; do not grant unrelated Graph permissions.
5. Actual Administrator Microsoft login, backend token validation, bound app session, renewal, role separation and logout passed 14 live checks in Chromium. Local-auth reset/change/disable/replay coverage is described separately in the Phase 4B report. Physical iPhone Safari popup/renewal remains pending. Clinical access requires the existing account/role/owner guards; no anonymous activation endpoint or authentication bypass exists.

## Verified OIDC and future domain exceptions

Phase 5 verified the public repository's immutable subject, required environment reviews, main restrictions, separate plan/apply/publisher identities and state scopes, runtime permissions boundary and actual PR/main release. Owner self-review is allowed in this single-owner repository; independent two-person approval is not claimed. Preserve the existing state firewall and use a fresh isolated one-job trusted runner for each cloud job. Keep unreviewed PR code away from cloud credentials. Future deployment remains explicitly gated by exact commit and reviewed digest. [public verification summary](../README.md#verification-and-evidence).

Provider HTTPS does not need custom DNS. Optional ACM/Cloudflare/Hostinger instructions in [STATIC_FRONTEND_DEPLOYMENT.md](STATIC_FRONTEND_DEPLOYMENT.md) remain future-only. No authoritative DNS access recovery, nameserver change, token creation or purchase was performed.

Local review remains `./scripts/Start-Local.ps1` and https://localhost:4200. Existing SQLite/private files/display names are preserved.
