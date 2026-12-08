# Tooth Fairy acceptance criteria

## Current final-acceptance disposition

The historical scenario definitions and execution matrix below are retained. Their obsolete BLOCKED/DEFERRED/SUPERSEDED entries are reconciled, by subscenario, in [public verification summary](../README.md#verification-and-evidence). The four current classifications are PASSED, FAILED, OWNER MANUAL VERIFICATION REQUIRED, and NOT APPLICABLE — APPROVED SCOPE REMOVAL.

The focused published back/forward, mobile route and theme follow-up passed 16/16 checks; the earlier inconclusive URL expectation was a test defect. Physical/accessibility acceptance remains open.

Current automated regression: **284 passed**, plus **30 native-console cases**. New actual cloud evidence covers appointment concurrency, clinical persistence, duplicate S3 events and a late upload after a tombstone. Physical Safari, screen-reader/actual zoom and named advanced cloud variants remain unverified. Quotas/F1/Cosmos/old clinical analytics/session/prompt contracts are superseded by explicitly approved alternatives; their removal is not counted as passing an old requirement. A passed local scenario does not certify every cloud variant. Final academic submission remains NO-GO pending the listed owner gates/deliverables.

## Phase 3C current boundary

Alternative B is locally implemented; no application provisioning/deployment/DNS change is authorized. All F1 attempts remain prohibited. Current evidence and superseding cloud design: [public verification summary](../README.md#verification-and-evidence), [architecture](ARCHITECTURE.md), [next sequence](CLOUD_DEPLOYMENT_PLAN.md). Earlier phase-specific descriptions below remain historical context and cannot authorize a retired resource or action.


Current local baseline: **Phase 2.5, December 7, 2026**. The owner’s Phase 2.5 brief supersedes conflicting Phase 1/2 requirements. Local implementation and verification are recorded in [public verification summary](../README.md#verification-and-evidence); cloud designs below remain proposals, not deployed functionality.

These were **planned scenarios in Phase 1**. The original requirements below are preserved. Phase 2 execution statuses and explicit local/cloud scope are recorded in the matrix at the end; the old Phase 1 statements are historical, not current implementation status. `L` = local pure rule/component; `I` = API/browser integration with explicitly synthetic dependencies; `C` = actual authorized cloud deployment. L/I cannot satisfy C. Freeze clocks and use two synthetic ownership identities. Existing Phase 0 tests remain unchanged.

| ID | Given / when | Required result | Level |
| --- | --- | --- | --- |
| AC-PAT-01 | Create valid synthetic patient, edit and reload | Stable ID, correct timestamps/ETag, saved edits, optional contact not required | L/I/C |
| AC-PAT-02 | Invalid name/date or foreign category | Turkish error, no write or information disclosure | L/I |
| AC-PAT-03 | I/İ/ı/i names and combined search/status/category/archive filters | Consistent normalized prefix results and paging, owner-scoped | L/I/C |
| AC-PAT-04 | Archive/restore a patient with history | Default lists/counts reflect archive; new child creation blocked; existing tasks/history retained without status cascades | L/I/C |
| AC-PAT-05 | Timeline exceeds one page | Every event reachable in chronological order, no missing/duplicate events | I/C |
| AC-PREF-01 | Initialize twice, add/rename/archive/restore custom treatment and procedure categories | One set of defaults, stable IDs, active-name uniqueness; system “Diğer” remains available | L/I/C |
| AC-PREF-02 | Change default reminder offsets | New appointment form adopts defaults; existing appointments unchanged; invalid offsets rejected | L/I |
| AC-PREF-03 | Read/edit settings or use a foreign category | Turkish/Istanbul fixed; ownership enforced; no cross-owner preferences/categories | I/C |
| AC-APT-01 | Create/reschedule future appointment | UTC storage and Istanbul display; failed reschedule preserves original slot | L/I/C |
| AC-APT-02 | Adjacent [10:00,10:30), [10:30,11:00), then 10:29 overlap | Adjacent succeeds, overlap 409; include containment, midnight and different patients of same owner | L/I/C |
| AC-APT-03 | Two simultaneous overlapping creates | Exactly one succeeds; Cosmos fence/session predicate revalidation prevents double booking | I/C |
| AC-APT-04 | Different owners share a time; terminal slot reopens | Owners independent; only planned slots block; reopening repeats future/overlap checks | L/I/C |
| AC-APT-05 | Complete appointment with several planned procedures | Only appointment changes; completion before start/no-show before end rejected | L/I |
| AC-APT-06 | Day/week/month/filter and cross-midnight fixtures | Same data in all views; Monday first; correct range intersection and mobile agenda | I/C |
| AC-PROC-01 | Add procedure inside a same-patient appointment | Required owned relationship; derived Istanbul date; cross-patient/owner, detached/new unlinked work and client-supplied plannedDate rejected; legacy records preserved | L/I |
| AC-PROC-02 | Complete/reopen/correct date/re-complete | Current completion follows state; history retained; no future/pre-treatment completion | L/I/C |
| AC-PROC-03 | Rename/archive referenced category | Stable ID/history references retained; archived type unavailable for new selection | I/C |
| AC-TOOTH-01 | Render chart | Exactly 32 unique FDI teeth: 18→11|21→28 and 48→41|31→38; patient right on viewer left | L/I visual |
| AC-TOOTH-02 | Single/multiple selection, remove chip, clear | Numbers/highlights agree; single replaces, multiple toggles; one procedure for multiple teeth | L/I |
| AC-TOOTH-03 | Whole-mouth/empty selected-teeth/invalid/duplicate values | Whole-mouth empty array valid; inconsistent or invalid selected-teeth payload rejected | L/I |
| AC-TOOTH-04 | Keyboard at 375/768/1440px and 200% zoom | Visible focus separate from selection, arrows/Home/End/Enter/Space work, labelled teeth, contained scrolling, no trap | I/manual |
| AC-TOOTH-05 | Open selected tooth's existing procedure history | Owner-scoped, accessible and read-only; no diagnostic inference | I/C |
| AC-REV-01 | Activate switch twice or replay request | One pending cycle/request event/reminder | L/I/C |
| AC-REV-02 | Withdraw pending request | Append withdrawn event; remove pending/effective reminder; clinical statuses unchanged | L/I |
| AC-REV-03 | Mark current cycle “Gösterildi” with note | Timestamp/event retained, pending cleared; orthodontist-recorded, never supervisor-approved wording | L/I |
| AC-REV-04 | Re-flag shown work, then replay old shown command | New cycle stays pending; stale action rejected; full history retained | L/I/C |
| AC-REV-05 | Complete/cancel procedure or appointment with pending review | Review remains pending until explicitly withdrawn/shown | L/I |
| AC-QUOTA-01 | SUPERSEDED — removed by owner | Inactive legacy data preserved; not a current passed scenario | Superseded |
| AC-QUOTA-02 | SUPERSEDED — removed by owner | Inactive legacy data preserved; not a current passed scenario | Superseded |
| AC-QUOTA-03 | SUPERSEDED — removed by owner | Inactive legacy data preserved; not a current passed scenario | Superseded |
| AC-QUOTA-04 | SUPERSEDED — removed by owner | Inactive legacy data preserved; not a current passed scenario | Superseded |
| AC-QUOTA-05 | SUPERSEDED — removed by owner | Inactive legacy data preserved; not a current passed scenario | Superseded |
| AC-REM-01 | Open/refresh before/after 24h/1h thresholds, including only opening in final hour | Most urgent enabled eligible reminder; no promise of closed-app delivery | L/I |
| AC-REM-02 | Repeated/concurrent refresh, read/dismiss, restart | Stable dedupe ID, no repeated unread reset or reappearing dismissed item | L/I/C |
| AC-REM-03 | Dismiss daily reminder, reach hourly threshold or reschedule | New genuine threshold/revision may alert; old reminder resolved | L/I |
| AC-REM-04 | Appointment passes end or review remains pending | Correct derived reminders; source resolution removes eligibility; no inferred clinical follow-up plan | L/I |
| AC-DASH-01 | Empty owner, then writes and completion reversal | Actual zero/count/list changes; explicit Istanbul today/current-month labels | L/I/C |
| AC-DASH-02 | Backend query failure | Explicit error/retry, no fake zero or cloud-connected badge | I |
| AC-OWN-01 | Entra session with missing/expired/wrong issuer/audience/ID token or missing scope; local session missing/invalid | 401/403; no anonymous routes, no invalid-bearer fallback to cookie; valid local auth is a separate supported method | I synthetic, C real Entra |
| AC-OWN-02 | Foreign IDs/parents/cursors/history/counts/read URLs and forged owner fields | No data or URL leakage; non-disclosing 404 or invalid DTO rejection | I/C |
| AC-OWN-03 | Different appUserIds with similar names, external oid across tenants, and account switch | External identities map explicitly to correct internal workspace; never email-match; browser clinical cache cleared | L/I/C |
| AC-OWN-04 | Missing/stale ETag, replay or changed replay payload | 428/412; one side effect on true replay; changed payload 409 | I/C |
| AC-OWN-05 | Archive parent/category races child create | Guard protocol preserves relationship/archive invariant | I/C |
| AC-ATT-01 | Synthetic JPEG/PNG≤5,000,000 bytes; request upload | Owner/relationship/limit checks, 120s exact signed POST, no raw-image Azure proxy | I/C |
| AC-ATT-02 | 5,000,001 bytes, false MIME, corrupt/animated/decompression-bomb image | Pre-sign reject where possible; decoder rejection otherwise; no thumbnail read | L/I/C |
| AC-ATT-03 | Upload directly to real private S3, without manually invoking processor | ObjectCreated invokes Lambda, thumbnail stored privately, trusted Cosmos status ready | **C mandatory** |
| AC-ATT-04 | Duplicate/out-of-order events, replayed versions and automatic retry | One accepted immutable result, no duplicate attachment/recursive trigger | I/C |
| AC-ATT-05 | Anonymous read/list, other-owner read, expired signed URL | Denied; owner gets only fresh exact-version access; no URL in logs/state/analytics | C |
| AC-ATT-06 | Browser upload success without AWS result or AWS unavailable | Pending/processing/error honestly displayed; bounded polling, no fake ready | I/C |
| AC-ATT-07 | Delete during processing, late event and older S3 versions | Tombstone blocks new reads/resurrection; cleanup confirmed or remains deleting; ≤60s already-issued URL limit documented | I/C |
| AC-ATT-08 | Late event after displayed expiry | Recover only for proven timely upload before processing deadline, never deleted work | I/C |
| AC-UI-01 | Eight clinical pages, separate admin shell, login/password/link forms and day/week/month views at three viewport sizes | Turkish wording/Tooth Fairy theme and shared logo; loading/empty/error/success states; header name/logout; no page overflow or clinical navigation for admin | I/manual |
| AC-UI-02 | Keyboard/screen reader/reduced motion | Correct labels, focus return/trapping, contrast measurements and non-color-only status | I/manual |
| AC-CLOUD-01 | Restart local test-only durable adapter; separately restart deployed API | Separate evidence for test persistence and genuine Cosmos persistence/ownership | I and C separately |
| AC-CLOUD-02 | Real login then patient→procedure→image flow | Azure API/data and AWS upload/event/result genuinely communicate | C |
| AC-CLOUD-03 | Successful synthetic attachment processing with analytics enabled | `file_upload_completed` visible in DebugView; every network payload/referrer free of patient/clinical/date/tooth/ID/token/sensitive-URL data | C |
| AC-CLOUD-04 | Bootstrap and competing remote-state writers | Private Blob/S3 state, locks and recovery verified, no state/plan in Git | C |
| AC-CLOUD-05 | Trusted PR, protected main merge and untrusted fork | Real plan/OIDC deployment; fork obtains no credentials; no permanent keys/public sensitive plans | C |
| AC-CLOUD-06 | Budgets, demonstration costs and approved teardown | Existing alerts preserved, course <$30 cap, gross/credit/cash separated, residual resources checked | C |
| AC-AUTH-01 | Active orthodontist submits correct local credentials over HTTPS | Secure session created, server appUserId/role resolved, own workspace accessible, no stored plaintext credential | I/C |
| AC-AUTH-02 | Unknown/wrong/inactive/locked local credentials | Same generic response, no username enumeration in error, dummy hash path and bounded rate/lockout behavior | L/I/C |
| AC-AUTH-03 | Linked active user selects Microsoft login | Real Entra token validated, bound session established, same appUserId/records as local login; no local-only substitute | I synthetic, C mandatory |
| AC-AUTH-04 | Matching username/email but unlinked Microsoft subject, forged/foreign link or concurrent duplicate link | Denied/no account auto-created; linking needs both proofs and explicit confirmation; one unique mapping | I/C |
| AC-AUTH-05 | Password change/reset, logout, deactivate then reactivate; replay earlier session or Entra token/session | Old app sessions rejected; token cutoff and active/version checks enforced; refresh cannot silently revive old session; no upstream Microsoft-token global-revocation claim | I/C |
| AC-AUTH-06 | Advance idle/absolute clocks, restart host, submit cross-site mutation | 30min idle/8h absolute expiry honored, session/rate state persistent, CSRF/origin checks deny; no insecure-cookie fallback | L/I/C |
| AC-AUTH-07 | Both roles change own password with wrong/current password; mandatory-change user tries clinical/admin/Entra access | Current proof required; replacement policy enforced; all prior sessions revoked; mandatory-change cannot be bypassed | I/C |
| AC-AUTH-08 | Username NFC/case variants, Turkish I/İ/ı/i, invisible characters and simultaneous create/rename | Normalization/allowlist correct, canonical uniqueness atomic, distinct Turkish letters preserved | L/I/C |
| AC-AUTH-09 | Invalid bearer with valid local cookie, mismatched Entra session identity, role forged in body/token | Fail closed without scheme fallback; only stored application role authorizes | I/C |
| AC-AUTH-10 | Inspect login/admin/password/link logs, network and analytics | No credential/hash/session/body/username analytics leakage; no GA4 initialization on these routes | I/C |
| AC-ADMIN-01 | Active Administrator logs in using valid local credentials (and linked Entra in cloud test) | Redirect to separate admin shell; account-only totals and own-password settings; no clinical preload | I/C |
| AC-ADMIN-02 | Administrator creates orthodontist with strong temporary credential | Role fixed server-side, unique user, empty clinical workspace, correct creation/status metadata, mandatory replacement; no credential echoed | I/C |
| AC-ADMIN-03 | Search/filter/edit users, including empty results and duplicate username | Correct account-only rows/counts, paging/status/date, no clinical fields/password/hash; ETag conflicts preserve data | I/C |
| AC-ADMIN-04 | Admin resets user password | Strong temporary hash only, 24h expiry, both-method sessions invalidated, next access limited to change flow, safe audit | I/C |
| AC-ADMIN-05 | Deactivate orthodontist, attempt API/read URL/Entra access, then reactivate | New access denied, data retained, old sessions remain invalid, documented in-flight/≤60s presigned URL limitation | I/C |
| AC-ADMIN-06 | Orthodontist directly calls admin routes; Administrator calls every clinical route with known patient/image IDs | Backend 403, no clinical data/URL/count disclosure; own password endpoint remains allowed | I/C |
| AC-ADMIN-07 | Forge Administrator creation/promotion or concurrently deactivate last active admin | Backend rejects role injection, unsupported admin mutation and zero-active-admin outcome; no UI bypass | L/I/C |
| AC-ADMIN-08 | Successful/failed account mutation, session audit and concurrent reset | Minimal protected actor/target/action/time/outcome, no password/hash/patient content; account change/audit atomic | I/C |
| AC-INIT-01 | Run future secure initialization on empty store twice | Exactly two approved active roles/usernames, secret input echo-disabled/provider-bound, hashes only; rerun creates/resets nothing | I/manual |
| AC-INIT-02 | Attempt public deployment with local demo flags or incomplete bootstrap promotion | Startup/preflight denies; strong replacement clears gate and revokes old sessions; production policy unchanged | I/C |
| AC-INIT-03 | Scan source/docs/seeds/config/Terraform/logs/history after initialization tests | Supplied demo passwords never present; tests use ephemeral generated credentials; no secret in process arguments/output | I/manual |
| AC-INIT-04 | Sole admin is locked out; unauthenticated caller tries recovery | No public recovery bypass; separately approved operator flow requires secure input, audit and revocation | I/manual |
| AC-WARN-01 | Owned patient has zero warnings; manually issue first valid warning | Persist one active record with server ID/time/owner, show exactly one 9px solid #DC2626 circle and accessible “1 aktif uyarı” | L/I/C |
| AC-WARN-02 | Issue three distinct manual warnings, then withdraw one with a reason | Three circles become two; exact active count 2; original category/note/date and withdrawal time/reason retained in history | L/I/C |
| AC-WARN-03 | New empty workspace/patient, or withdraw all remaining warnings | Count 0 from completed persisted query, no circles/empty badge; history retained and profile numeric zero | L/I/C |
| AC-WARN-04 | Counts 5, 6, 8 and a long history spanning pages | Five circles at most; correct +1/+3 overflow and exact tooltip; no warning-record quota or history loss | L/I |
| AC-WARN-05 | All seven categories, Diğer custom reason, optional blank note; malformed category/status/owner/time/text | Valid manual inputs accepted; canonical labels preserved; invalid combinations/forged server fields rejected; escaped plain-text rendering | L/I |
| AC-WARN-06 | Mark appointment noShow, complete/cancel treatment work, add many warnings | No automatic warning; warnings never send patient messages, block appointments/treatment, alter reviews or create notification jobs | L/I |
| AC-WARN-07 | Restart test durable adapter, then independently restart real cloud API | Same warnings/history/derived active counts; local proof and genuine Cosmos proof recorded separately | I/C |
| AC-WARN-08 | Mix zero/nonzero counts, existing filters, ties, archived patients and more patients than one page | Correct all/with/without filters; global count ASC/DESC before paging; deterministic ties; changed-revision cursor refreshes safely | L/I/C |
| AC-WARN-09 | Issue/withdraw while list/profile/calendar/upcoming/procedure/review/search surfaces are mounted; older read finishes late | All mounted indicators update from shared count/revision; stale result cannot overwrite; tab/focus refresh reloads saved count | I |
| AC-WARN-10 | Replay withdrawal/create command; two simultaneous withdrawals; conflicting revised reason | One logical effect, no negative/double decrement or history overwrite; safe ETag/idempotency outcomes; count still matches actual active rows | I/C |
| AC-WARN-11 | Another Orthodontist requests history/create/withdraw/counts, including mixed-owner batch and forged owner | Non-disclosing 404/invalid DTO rejection, no warning/count disclosure; both local and Entra resolve to correct appUserId | I/C |
| AC-WARN-12 | Administrator directly calls all warning endpoints or tries clinical warning summaries | Backend 403; no categories/notes/counts/IDs in admin views or account API; no navigation-only protection | I/C |
| AC-WARN-13 | Inspect warning actions, searches/tooltips, logs and all GA4 requests | No warning event/category/count/note/reason/ID/patient data in analytics or body logs; synthetic fixtures only | I/C |
| AC-WARN-14 | Keyboard, touch, screen reader, high zoom, mobile and no-color perception | Exact text count on hover/focus/tap, accessible history access, Escape dismisses tooltip; no animation/text inside dots; no reliance on color | I/manual |
| AC-WARN-15 | Count > one query page and many displayed patients; concurrent write or forced query failure | Batched projections, no per-row queries; complete revision-consistent totals or explicit error; never truncated/fake zero; committed mutation survives recount failure | I/C |
| AC-WARN-16 | Archive/deactivate then restore/reactivate owner/patient with warning history | History/count retained; archived patient allows read/withdraw but no new issue until restore; inactive owner denied; no delete/automatic withdrawal | I/C |

## Evidence and execution

Phases 2 and 2.5 execute local L and synthetic I suites, including local credential/session policy and admin boundaries; retain the foundation health tests. If product labels change during approved implementation, update only corresponding assertions while retaining health behaviors; never delete/weaken baseline tests. Real local authentication must not be confused with injected test principals; test identities never become a production bypass. Authentication/admin/initialization local variants are now exercised; real Entra variants remain cloud work.

Phase 4 adds provider/security integration; Phase 6 runs C against real authorized resources. Capture scenario ID, expected/actual outcome, timestamp and sanitized evidence. No real patient/contact/photo in fixtures, screenshots or recordings. Manually invoking Lambda, mocking an AWS response or showing a static dashboard is not a substitute for C evidence.

**No Tooth Fairy acceptance scenario above was executed in Phase 1**, including all new patient-warning scenarios. The warning amendment adds planned rules/UI/data/API tests only. Actual regression/document checks are in [public verification summary](../README.md#verification-and-evidence).

## Phase 2 local execution matrix

Executed 2026-12-07, Europe/Istanbul. **PASSED means the implemented local L/I behavior and documented Phase 2 adaptations**, not every cloud variant of the original row. Every C variant remains unverified. DEFERRED TO CLOUD PHASE identifies scenarios whose defining external-provider behavior cannot be exercised here. BLOCKED identifies actual remaining manual assistive-technology/real browser-zoom checks; automated keyboard, accessible labels and responsive layout are not represented as a screen-reader audit. No rows were deleted or renumbered.

Evidence files are under `backend/CloudProject.Api.Tests`, `frontend/src/app`, `tests/e2e`; concrete counts, commands, screenshots, adaptations and limitations are in [public verification summary](../README.md#verification-and-evidence).

| ID | Phase 2 result | Actual evidence / scope |
| --- | --- | --- |
| AC-PAT-01 | PASSED | PatientWarningTests; SecurityMatrixTests; browser patient flow |
| AC-PAT-02 | PASSED | PatientWarningTests; SecurityMatrixTests; browser patient flow |
| AC-PAT-03 | PASSED | PatientWarningTests; SecurityMatrixTests; browser patient flow |
| AC-PAT-04 | PASSED | PatientWarningTests; SecurityMatrixTests; browser patient flow |
| AC-PAT-05 | PASSED | Paged procedure/review event timeline verified; appointments/warnings/images are complete separate profile histories, per documented local API adaptation. |
| AC-PREF-01 | PASSED | PatientWarningTests; SecurityMatrixTests; owner partition checks |
| AC-PREF-02 | PASSED | PatientWarningTests; SecurityMatrixTests; owner partition checks |
| AC-PREF-03 | PASSED | PatientWarningTests; SecurityMatrixTests; owner partition checks |
| AC-APT-01 | PASSED | AppointmentReminderTests; BoundaryTests; calendar/component/browser checks |
| AC-APT-02 | PASSED | AppointmentReminderTests; BoundaryTests; calendar/component/browser checks |
| AC-APT-03 | PASSED | Local immediate SQLite transaction has one winner. Cosmos fence/session proof is deferred. |
| AC-APT-04 | PASSED | AppointmentReminderTests; BoundaryTests; calendar/component/browser checks |
| AC-APT-05 | PASSED | AppointmentReminderTests; BoundaryTests; calendar/component/browser checks |
| AC-APT-06 | PASSED | AppointmentReminderTests; BoundaryTests; calendar/component/browser checks |
| AC-PROC-01 | PASSED | ProcedureReviewTests; procedure/review regressions; browser flow |
| AC-PROC-02 | PASSED | ProcedureReviewTests; procedure/review regressions; browser flow |
| AC-PROC-03 | PASSED | ProcedureReviewTests; procedure/review regressions; browser flow |
| AC-TOOTH-01 | PASSED | odontogram component tests; browser keyboard and rendered chart |
| AC-TOOTH-02 | PASSED | odontogram component tests; browser keyboard and rendered chart |
| AC-TOOTH-03 | PASSED | odontogram component tests; browser keyboard and rendered chart |
| AC-TOOTH-04 | BLOCKED | Keyboard/focus/labels and responsive checks passed, including a 720 CSS-pixel zoom-equivalent viewport. Actual screen-reader/high-zoom human audit is not performed; retain as a manual release gate. |
| AC-TOOTH-05 | PASSED | odontogram component tests; browser keyboard and rendered chart |
| AC-REV-01 | PASSED | ProcedureReviewTests; paged event history; browser shown flow |
| AC-REV-02 | PASSED | ProcedureReviewTests; paged event history; browser shown flow |
| AC-REV-03 | PASSED | ProcedureReviewTests; paged event history; browser shown flow |
| AC-REV-04 | PASSED | ProcedureReviewTests; paged event history; browser shown flow |
| AC-REV-05 | PASSED | ProcedureReviewTests; paged event history; browser shown flow |
| AC-QUOTA-01 | SUPERSEDED | Owner removed quota tracking in Phase 2.5; not a current passed scenario. Legacy records are preserved. |
| AC-QUOTA-02 | SUPERSEDED | Owner removed quota tracking in Phase 2.5; not a current passed scenario. Legacy records are preserved. |
| AC-QUOTA-03 | SUPERSEDED | Owner removed quota tracking in Phase 2.5; not a current passed scenario. Legacy records are preserved. |
| AC-QUOTA-04 | SUPERSEDED | Owner removed quota tracking in Phase 2.5; not a current passed scenario. Legacy records are preserved. |
| AC-QUOTA-05 | SUPERSEDED | Owner removed quota tracking in Phase 2.5; not a current passed scenario. Legacy records are preserved. |
| AC-REM-01 | PASSED | AppointmentReminderTests; DashboardLegacyTests; persisted read/dismiss states |
| AC-REM-02 | PASSED | AppointmentReminderTests; DashboardLegacyTests; persisted read/dismiss states |
| AC-REM-03 | PASSED | AppointmentReminderTests; DashboardLegacyTests; persisted read/dismiss states |
| AC-REM-04 | PASSED | AppointmentReminderTests; DashboardLegacyTests; persisted read/dismiss states |
| AC-DASH-01 | PASSED | DashboardLegacyTests; SecurityMatrixTests populated projection; browser failure/retry |
| AC-DASH-02 | PASSED | DashboardLegacyTests; SecurityMatrixTests populated projection; browser failure/retry |
| AC-OWN-01 | PASSED | Local missing/invalid session and bearer-with-cookie denial passed. Real Entra issuer/audience/scope matrix remains cloud work. |
| AC-OWN-02 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; ETag/receipt tests |
| AC-OWN-03 | DEFERRED TO CLOUD PHASE | Local account isolation/cache clearing passed; real (tid,oid) linking and account-method mapping are not configured. |
| AC-OWN-04 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; ETag/receipt tests |
| AC-OWN-05 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; ETag/receipt tests |
| AC-ATT-01 | PASSED | PASSED under the Phase 2 local-upload amendment: authorized byte upload and private thumbnail. 120s S3 signed POST/no-Azure-proxy contract is deferred. |
| AC-ATT-02 | PASSED | AttachmentTests; BoundaryTests; private upload/restart browser flow |
| AC-ATT-03 | DEFERRED TO CLOUD PHASE | Real AWS events/private S3/versioned URLs is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-ATT-04 | DEFERRED TO CLOUD PHASE | Real AWS events/private S3/versioned URLs is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-ATT-05 | DEFERRED TO CLOUD PHASE | Real AWS events/private S3/versioned URLs is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-ATT-06 | PASSED | Local processing/rejection/error states are honest. AWS unavailable/pending integration is unconfigured. |
| AC-ATT-07 | PASSED | Local deletion-during-processing tombstone test passed. S3 versions and issued-URL expiry are deferred. |
| AC-ATT-08 | DEFERRED TO CLOUD PHASE | Real AWS events/private S3/versioned URLs is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-UI-01 | PASSED | mvp.spec.ts; four viewport screenshot sets; visual inspection |
| AC-UI-02 | BLOCKED | Keyboard/focus/labels and responsive checks passed, including a 720 CSS-pixel zoom-equivalent viewport. Actual screen-reader/high-zoom human audit is not performed; retain as a manual release gate. |
| AC-CLOUD-01 | DEFERRED TO CLOUD PHASE | Actual local API process restart retained session, patient, warnings and image. Genuine Cosmos persistence remains unverified. |
| AC-CLOUD-02 | DEFERRED TO CLOUD PHASE | Real cloud deployment/integration is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-CLOUD-03 | DEFERRED TO CLOUD PHASE | Real cloud deployment/integration is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-CLOUD-04 | DEFERRED TO CLOUD PHASE | Real cloud deployment/integration is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-CLOUD-05 | DEFERRED TO CLOUD PHASE | Real cloud deployment/integration is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-CLOUD-06 | DEFERRED TO CLOUD PHASE | Real cloud deployment/integration is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-AUTH-01 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser login/change |
| AC-AUTH-02 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser login/change |
| AC-AUTH-03 | DEFERRED TO CLOUD PHASE | Real Entra identity/linking is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-AUTH-04 | DEFERRED TO CLOUD PHASE | Real Entra identity/linking is not configured or provisioned. Local substitutes do not satisfy this criterion. |
| AC-AUTH-05 | PASSED | Local security-version/session revocation passed; Entra token cutoff/bound-session proof is deferred. |
| AC-AUTH-06 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser login/change |
| AC-AUTH-07 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser login/change |
| AC-AUTH-08 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser login/change |
| AC-AUTH-09 | PASSED | Invalid bearer with valid cookie and role injection denied locally. Real Entra session-identity mismatch remains deferred. |
| AC-AUTH-10 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser login/change |
| AC-ADMIN-01 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser account flow |
| AC-ADMIN-02 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser account flow |
| AC-ADMIN-03 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser account flow |
| AC-ADMIN-04 | PASSED | Local reset, 24h expiry and forced replacement passed. Both-method Entra revocation requires real integration. |
| AC-ADMIN-05 | PASSED | Local disabled-account private reads denied; reactivation preserves data and does not revive sessions. In-flight bytes cannot be retracted. |
| AC-ADMIN-06 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser account flow |
| AC-ADMIN-07 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser account flow |
| AC-ADMIN-08 | PASSED | IdentityTests; SecurityMatrixTests; BoundaryTests; browser account flow |
| AC-INIT-01 | PASSED | IdentityTests; BoundaryTests; masked operator initializer; source/secret checks |
| AC-INIT-02 | PASSED | IdentityTests; BoundaryTests; masked operator initializer; source/secret checks |
| AC-INIT-03 | PASSED | IdentityTests; BoundaryTests; masked operator initializer; source/secret checks |
| AC-INIT-04 | PASSED | No public recovery bypass. Lockout expiry is supported; lost sole-admin password needs separately authorized operator recovery, which is not implemented. |
| AC-WARN-01 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-02 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-03 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-04 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-05 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-06 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-07 | PASSED | Local restart proof only; Cosmos restart remains required. |
| AC-WARN-08 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-09 | PASSED | Shared count/revision updates, older-result rejection and patient focus refresh verified; mounted views use the shared component. |
| AC-WARN-10 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-11 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-12 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-13 | PASSED | Analytics stays inactive; no warning/body collection. Real GA4 network proof deferred. |
| AC-WARN-14 | BLOCKED | Keyboard/focus/labels and responsive checks passed, including a 720 CSS-pixel zoom-equivalent viewport. Actual screen-reader/high-zoom human audit is not performed; retain as a manual release gate. |
| AC-WARN-15 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |
| AC-WARN-16 | PASSED | PatientWarningTests; SecurityMatrixTests; BoundaryTests; shared indicator/cache components; browser flow |

Totals: **81 PASSED (local scope), 13 DEFERRED TO CLOUD PHASE, 3 BLOCKED, 0 FAILED** after the final successful regression run. These are scenario classifications, not automated test counts.

## Phase 2.5 acceptance additions

The Phase 2 matrix is a historical local baseline. Quota rows are explicitly SUPERSEDED. The current regression suite rechecks the remaining behavior, with the local/cloud/manual distinction retained. Tests and acceptance scenarios are different counts.

| ID | Current local scenario | Evidence / outcome |
| --- | --- | --- |
| AC-25-01 | No synthetic/development clutter in normal screens; restrictions retained in docs/fixtures | Source and screenshot inspection |
| AC-25-02 | Same-day Istanbul date, 08:00 adjustable default, early/midnight handling; valid custom same/previous day; reject at/after start | API + frontend + browser tests |
| AC-25-03 | Reminder read/dismiss/revision/dedupe survives restart; failed reschedule preserves slot | AppointmentReminderTests and Phase25AppointmentTests |
| AC-25-04 | First calendar visit is month; views retain selected date, today/arrows and overflow work | Browser calendar/history and unit tests |
| AC-25-05 | Whole rows/cards open details by pointer/Enter; nested actions do not navigate | Shared interaction tests and browser flows |
| AC-25-06 | Multiple associations, names/teeth/status/review; reassign visible on back; detaching rejected; status independence | Backend projection/lifecycle, component refresh and browser association tests |
| AC-25-07 | Quota UI/API/service/reminders absent; persisted legacy definitions/states retained after reopen | DashboardLegacyTests; browser absence/404 |
| AC-25-08 | iOS-style accessible switch, disabled/keyboard/reduced-motion; review cycles/history retained | Shared switch tests, browser review flow, CSS and screenshots |
| AC-25-09 | Real routed forms/details for patient/appointment/procedure/warning/review/image/category/admin | Router source and browser workflow/history matrix; no application dialog |
| AC-25-10 | Native back/forward/cancel preserves detail/list/date/filter; no unsaved-change prompt on navigation, refresh or close (owner follow-up); no saved-form stack | Browser history tests; physical iOS/Android gestures remain MANUAL |
| AC-25-11 | Seven required viewport sizes, no page overflow, readable calendar/forms/cards/bottom navigation | Rendered browser assertions and screenshot inspection |
| AC-25-12 | Clinical owner isolation/admin exclusion, guards, warnings/odontogram/images/persistence unchanged | Full backend regression and browser restart/role/privacy flows |

Actual execution results and unresolved manual acceptance items are listed in the [public verification summary](../README.md#verification-and-evidence). No removed scenario is counted as passed and no simulated viewport is claimed as a physical device.


## Appointment-workflow follow-up (December 7)

- New work starts inside a visit and saves back to it; one visit may contain several independently completed procedures.
- Pending dates follow edit/replan atomically; stale ETags fail; failed overlapping moves leave linked work untouched. Completed/cancelled date snapshots and actual completion times remain historical.
- Cancelled/no-show visits never imply procedure completion and reject new/in-progress/completed work until replanned.
- Existing unlinked records retain notes/dates/history and may be explicitly linked without fabricating an appointment.
- Local display-name maintenance changes no credentials, sessions, roles or clinical records.
