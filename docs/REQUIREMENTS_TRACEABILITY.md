# Requirements traceability

## Final delivery acceptance

The December 9 final delivery audit confirms real evidence for requirements **1–10**. Requirement **11 is incomplete under the requested merge-triggered deployment requirement**: PR checks/plans and Azure/AWS OIDC main deployment are VERIFIED, but the deployment workflow is manually dispatched. Automatic deployment on merge is NOT STARTED. The workflow definition and actual successful run both use `workflow_dispatch`; no automatic merge-trigger behavior is claimed. See the [public evidence](../README.md#verification-and-evidence).

The unchanged application retains its **284-test** regression baseline, **30 native-console cases** and **16 focused live checks**. The owner supplied a playable **8:45 English video**, sanitized real cost screenshots and final academic attribution. Physical Safari and human accessibility acceptance remain incomplete. Final academic acceptance remains **NO-GO while the criterion 11 trigger gap is unresolved**; documentation publication alone does not fix it. Historical phase counts below are not current totals.

Phase 4A provisioned approved Alternative B; Phase 4B published Angular and verified the actual authenticated AWS workflow. **Creation/configuration, application functionality and end-to-end demonstration remain separate milestones.** Cloud VERIFIED below applies only to the named live checks. F1/Cosmos are retired; Phase 5 is VERIFIED for the named delivery/analytics checks, and final delivery preparation is in progress. [public verification summary](../README.md#verification-and-evidence).

Status vocabulary: **NOT STARTED** = no implementation; **SCAFFOLDED** = boundary only; **IMPLEMENTED** = executable code/configuration exists; **VERIFIED** = the stated test/real evidence passed. Local and cloud evidence are separate.

| Mandatory criterion | Current implementation | Local evidence/status | Real cloud evidence and remaining work |
| --- | --- | --- | --- |
| 1. Two communicating clouds | Azure Blob Angular -> AWS HTTP API/.NET Lambda | IMPLEMENTED; public runtime configuration and cross-origin client tested | VERIFIED: actual Azure page login and signed browser upload use AWS; exact-origin CORS passed |
| 2. Browser frontend | Existing Turkish Angular product, mobile routes/theme, static bridge | VERIFIED locally; latest CI has 56 unit and 20 browser tests | VERIFIED: latest 27 published assets match SHA-256; desktop/mobile Chromium render and routes passed; physical iPhone Safari pending |
| 3. Backend API | Existing ASP.NET .NET 10 with real AWS HTTP API v2 adapter | VERIFIED locally; backend integration/transport tests | VERIFIED: actual authenticated operations, role/session revocation/refresh replay controls; 70-call sample / 15,066 ms billed API duration |
| 4. Persistent database | DynamoDB production adapter; SQLite development | VERIFIED against official local emulator including concurrency and failure injection | VERIFIED: real patient survives new session; strong count, idempotency, stale ETag and owner isolation passed; live simultaneous appointment 201/409 race subsequently passed |
| 5. Event-triggered serverless | Separate .NET S3 ObjectCreated handler | VERIFIED locally with genuine event envelope and duplicate/content/deletion tests | VERIFIED: genuine browser upload triggers processor; ready row, private thumbnail and CloudWatch invocation observed; live duplicate/late-event checks subsequently passed; wider fault variants remain separate |
| 6. Private object storage | Versioned private S3 and constrained direct POST/private GET | IMPLEMENTED, SDK policy and fake-object tests VERIFIED | VERIFIED: signed POST 204, original/thumbnail links 200, unsigned objects 403, foreign owner 404 |
| 7. Managed secrets | Secrets Manager HMAC, SSM encrypted Data Protection keys | IMPLEMENTED; key replacement and secret-rotation substitutes VERIFIED | HMAC initialization complete and version preserved; actual upload signing/processor validation passed without operator reading secret; SSM replacement/decrypt pending |
| 8. Entra sign-in/backend validation | MSAL PKCE, explicit links, JWT plus bound persistent session | IMPLEMENTED; real RSA claim/security/revocation tests VERIFIED locally | VERIFIED: owner explicitly linked existing admin, actual Microsoft login maps same appUserId; token/session binding, role limits, renewal and logout passed 14 live checks; physical Safari and broader scenarios pending |
| 9. GA4 custom event | Direct GA4; consent-gated allowlisted app_action/dashboard_opened; aggregate shared identifiers | VERIFIED: 10 focused analytics/session tests; actual Google payload inspected with transmission aborted | VERIFIED: live Google request HTTP 204; exact Measurement ID/event/consent and privacy payload passed 10 checks. Owner confirms Realtime app_action/action=dashboard_opened and disabled Enhanced Measurement/automatic measurements |
| 10. Terraform/remote state | Azure/AWS application + bootstrap roots, optional edge root | Five schema validations / 17 tests VERIFIED; four remote states and actual provisioning cloud VERIFIED | Phase 4A: 36 additions and original 14 preserved. Phase 5: 36 OIDC/permission additions, all prior 50 resource IDs and four state lineages preserved; locked apply and post-release zero-drift VERIFIED |
| 11. OIDC CI/CD and deployment on merge | Quality and protected PR plans; manual main apply/publish | VERIFIED: quality, plan and scoped OIDC; automatic merge trigger NOT STARTED | Real protected manual deployment succeeded with exact commit/digest. Both source and run event are `workflow_dispatch`; the merge-triggered portion remains unmet. Live rollback demonstration remains separate |

Requirements 1–10 retain the named real cloud evidence above. Requirement 11 has working PR/OIDC/manual-release evidence but lacks the required automatic merge trigger. Physical-browser, accessibility and advanced recovery scenarios remain separately qualified.

| Additional requirement | Current status |
| --- | --- |
| Existing USD 5 alerts | Rechecked after provisioning, preserved; delivery not exercised |
| Low gross cost | Model 0.614257/7 days and 1.930470/30 days with reserve; burst caveat in cost report |
| Source/IaC/workflows published | VERIFIED: audited source published to public GitHub; protected main and PR #1; no credentials/state/private plans published |
| Synthetic-only demonstration/video | Real synthetic cloud workflow VERIFIED; demonstration video not recorded |
| Security/privacy/cleanup | Implemented local controls and documented limits; cleanup requires separate authorization |

## Tooth Fairy product-to-design coverage

All stories below are approved scope with a completed Phase 1 design. **Phase 2.5 clinical/local-auth/admin implementations are locally VERIFIED by their suites and screenshots. Phase 3C added cloud adapters; Phase 4B verified the selected authenticated workflow listed above. Full clinical cloud acceptance, screen-reader and actual browser-zoom validation remain open; Phase 5 separately verified GA4 ingestion.** “Design complete” never means that an endpoint or screen exists. Full scenarios: [acceptance criteria](ACCEPTANCE_CRITERIA.md); next scope boundary: [roadmap](PROJECT_ROADMAP.md).

| Story | Product rules | Data/API/UI design | Acceptance coverage |
| --- | --- | --- | --- |
| DT-01 Dashboard | BR-09 | Dashboard projections, GET dashboard, Genel Bakış | AC-DASH-01–02 |
| DT-02 Patients | BR-01/02 | patient/category, patient endpoints, list/profile/timeline | AC-PAT-01–05 |
| DT-03 Appointments | BR-03 | appointment/ownerGuard, calendar/status endpoints, day/week/month | AC-APT-01–06 |
| DT-04 Procedures | BR-04 | procedure/procedureEvent, status/history endpoints and forms | AC-PROC-01–03 |
| DT-05 Teeth | BR-04 | selectedTeeth/scope validation, original 32-tooth SVG | AC-TOOTH-01–05 |
| DT-06 Supervisor tracking | BR-05 | review summary + append-only reviewEvent/cycle, Hoca Kontrolü | AC-REV-01–05 |
| DT-07 Quotas | BR-06 SUPERSEDED | Removed in Phase 2.5; inactive stored data retained | AC-QUOTA-01–05 SUPERSEDED; AC-25-07 verifies absence/preservation |
| DT-08 Reminders | BR-07 | projections + reminderState, refresh/state endpoints and bell/page | AC-REM-01–04 |
| DT-09 Private images | BR-08 | attachment lifecycle, signed policy/event/thumbnail/reconciliation | AC-ATT-01–08 |
| DT-10 Ownership | BR-01/09/10/12 | appUserId partitions, local/Entra validation, role/active/version checks | AC-OWN-01–05, AC-AUTH-03/05/09, AC-ADMIN-06 |
| DT-11 Preferences/categories | BR-02/04/07 | preferences/category, initialize/edit/archive, Ayarlar | AC-PREF-01–03 |
| DT-12 Academic integration | BR-08/09 | Azure/AWS workflow, GA4, Terraform/OIDC/evidence | AC-CLOUD-01–06 |
| DT-13 Authentication | BR-10/12 | local hash/session, Entra token/session, explicit links, Turkish login/change/logout | AC-AUTH-01–10 |
| DT-14 Administration | BR-11/12 | identity directory, account APIs, separate admin shell, no clinical permission | AC-ADMIN-01–08 |
| DT-15 Secure initialization | BR-10/11 | interactive bootstrap, canonical username reservation, strong cloud-promotion gate | AC-INIT-01–04 |
| DT-16 Patient warnings | BR-13/14 | patientWarning persistence, manual create/history/withdraw, batched derived counts, warning filters/global sort, shared accessible dots | AC-WARN-01–16 |
| All user-facing stories | Turkish/responsive constraint | Routed clinical forms/details + login/admin/settings, logo and shared accessible warning indicators | AC-UI-01–02, AC-ADMIN-01, AC-AUTH-01, AC-WARN-09/14 |

Shared design references: [requirements](PRODUCT_REQUIREMENTS.md), [data model and ER diagram](DATA_MODEL.md), [API contracts](API_CONTRACT.md), [wireframes and interaction specification](UI_UX_SPECIFICATION.md), [cloud architecture](ARCHITECTURE.md), [security](SECURITY_DESIGN.md), [analytics](ANALYTICS_PLAN.md). No payment, prescription, patient/supervisor portal, AI, SMS/email or native mobile feature is added.

## Phase 2 implementation evidence

| Milestone | Implementation | Status / evidence |
| --- | --- | --- |
| 2A | SQLite document adapter, validation, ownership, ETags/receipts | VERIFIED locally: PersistenceTests, PatientWarningTests, SecurityMatrixTests |
| 2B | Local sessions, masked initializer, admin directory, expiry/revocation | VERIFIED locally: IdentityTests, SecurityMatrixTests, BoundaryTests, real browser |
| 2C | Turkish shell, login, role navigation, original SVG assets | VERIFIED locally: component/browser suites and rendered screenshots |
| 2D | Patient profiles, archive, seven manual warning categories/counts/history | VERIFIED locally: PatientWarningTests, SecurityMatrixTests, browser workflow |
| 2E | Calendar/status/overlap, test clock, persistent reminders | VERIFIED locally: AppointmentReminderTests, BoundaryTests, calendar screenshots |
| 2F | FDI chart, procedure/history/review cycles | VERIFIED locally: ProcedureReviewTests, odontogram component/browser keyboard tests |
| 2G | Stored-data dashboard; historical quota portion superseded | DashboardLegacyTests verifies dashboard/reversal, absent quota surfaces and preserved legacy rows |
| 2H | Bounded private files, actual decoding/thumbnails, tombstones | VERIFIED locally: AttachmentTests, BoundaryTests, upload/restart browser flow |
| 2I | Full workflow, responsive screenshots, quality gates and reports | See exact results and remaining manual limits in [public verification summary](../README.md#verification-and-evidence) |

The [acceptance matrix](ACCEPTANCE_CRITERIA.md#phase-2-local-execution-matrix) classifies each scenario separately. A local PASSED entry never certifies a C/cloud variant. The historical local evidence below is supplemented by the named Phase 4B/5 live checks in the current matrix above; the complete university project is not declared complete.

## Historical Phase 2.5 evidence

| Change | Implementation | Verification |
| --- | --- | --- |
| Concise professional Turkish UI | Shared shell and clinical/admin screens; synthetic-only development procedures retained | Rendered seven-viewport suite; source review |
| Same-day/custom reminders | AppointmentReminders; nullable fields; reminder-time helper | Phase25AppointmentTests; reminder-time.spec; browser early-time/custom/edit case |
| Month-first modern calendar | AppointmentsComponent, refinements.css | Calendar component tests and browser view/date/history/overflow |
| Whole cards/rows and nested actions | RowLinkDirective | interactions.spec; browser patient Enter, event surface, nested switch/action |
| Multiple linked procedures | AppointmentEndpoints.ProcedureLinks, required appointment in Procedure PUT | API lifecycle, component refresh and browser reassignment; detaching rejected |
| Review switch | SwitchComponent, unchanged review commands/history | Component semantics/disabled tests; browser withdraw/show/re-flag history |
| Quota removal | No route/page/endpoints/service/dashboard field or seed | DashboardLegacyTests and browser 404/navigation absence; old cases SUPERSEDED |
| Mobile routes and history | routes.ts, workflow frame, NavigationService | Browser actual URL transitions, back/forward, prompt-free unsaved edits on navigation/refresh/close, filters and role guards |
| Responsive visuals | Shared tokens, mobile cards/bottom navigation, safe-area CSS | Seven specified viewport screenshots; physical gestures remain manual |
| Preserved clinical/security behavior | Existing owner/role/session/ETag/storage boundaries | Full API suite; real API restart/image/workflow and cross-role browser tests |

Exact commands, counts, image paths and limitations are in [public verification summary](../README.md#verification-and-evidence). No cloud status is advanced by these local results.
