# Tooth Fairy API contract

Phase 3C preserves /api/v1 business contracts and the exact public /api/health JSON while adding production cloud adapters. SQLite/private-file local mode remains. No cloud deployment is claimed.

Cloud authentication adds POST /auth/refresh with {refreshToken}, a five-minute rotating memory bearer, and Entra session/link endpoints. Cookie mode retains the seven-day secure host cookie and antiforgery; bearer mode uses X-Session-Transport and exact Origin protection. Link proof uses the JSON field accessToken. Login responses keep user/authMethod/sessionExpiresAt/entraConfigured and add accessToken/refreshToken/accessExpiresAt only in bearer mode. GET /auth/me returns the existing user envelope.

Local Entra remains unconfigured unless a cloud configuration is deliberately selected; there is no fake login. Production rejects local persistence and demonstration credentials. Protected owner/filter/revision-bound pagination remains default 25/max 100; DynamoDB materializes scoped projections, not Cosmos continuations.

The detailed clinical tables below retain established product semantics. Current route handlers are authoritative for DTO/status details; some detail ETags are exposed in JSON only. [Authentication](SERVERLESS_AUTHENTICATION.md), [storage](DYNAMODB_MIGRATION.md), [public verification summary](../README.md#verification-and-evidence).

## Common protocol and protection

- Clinical endpoints require the **Orthodontist** role and an active resolved application identity. Local requests use a validated server session cookie; Entra requests require a bound app session (cookie or X-App-Session) plus a validated API access token with `access_as_user`. Ownership is server-derived appUserId. Admin routes require Administrator and never expose clinical data. Health remains public; OpenAPI remains development-only. Authentication and account exceptions below supersede generic business-command conventions.
- API-owned IDs are opaque UUIDs (system categories may have documented stable IDs). Reject unknown or server-owned input properties such as `ownerKey`, `createdAt`, `endAt`, review history, object keys or processing status with 400. Never silently honor a forged owner value.
- Creation returns 201 with `Location`; reads/updates/commands return 200 with a representation unless stated otherwise. Every mutable representation includes `etag`. Detail responses also set `ETag`; list items carry their own ETag for actions.
- Mutating an existing resource requires `If-Match: <opaque-etag>`. Missing ->428; stale ->412. No `If-Match: *` override. All POST/PUT/PATCH/DELETE business commands additionally require a UUID `Idempotency-Key` retained for 24h. Replay rules follow [DATA_MODEL.md](DATA_MODEL.md).
- `application/json`; request bodies ≤64 KiB; plain-text notes only. Responses containing patient/clinical/authorization data use `Cache-Control: no-store`. Do not log bodies, search queries, Authorization, signed URLs or concrete patient paths.
- Lists use `?pageSize=25&cursor=<opaque>`; maximum 100. Envelope: `{items: [...], nextCursor: null|string, generatedAt: <UTC>}`. Invalid or wrong-owner/filter cursor ->400. Sorting is server allowlisted, never arbitrary SQL fragments.
- Date-only values are `YYYY-MM-DD`; instants require an explicit UTC/offset and are normalized to UTC. Response instants are `Z`. Date ranges for calendar/query APIs use inclusive `from` and exclusive `to` instants. No ambiguous local datetime input at the API boundary.

Errors use Problem Details: `{type, title, status, code, traceId, errors?}`. `code` drives Turkish UI copy. No SQL, exception messages, object paths or other patient's details. Use 400 for invalid input, 401 for missing/invalid token, 401 for an invalid delegated scope, 404 for absent/foreign records, 409 for business conflict/idempotency conflict, 412/428 for concurrency, 413 for request/image limits, 415 for unsupported declared content type, 429 for bounded limits, 502/503 for AWS temporary failure. Respect `Retry-After` where supplied; do not silently retry non-idempotent commands.

Field bounds supplement product rules: clinical/appointment notes ≤4,000 characters, review note ≤2,000, optional phone ≤32 and email ≤254 with basic format validation; no delivery/verification service. Empty optional strings normalize to null. Category names are 1–80 trimmed characters. Upload checksum is exactly 64 lowercase hexadecimal SHA-256 characters; byte count is a positive integer within BR-08. Validate enum membership, array length/uniqueness and relationship types before any mutation/signing. Return field-specific Turkish errors without echoing supplied values into logs.

```json
{
  "type": "about:blank",
  "title": "Randevu saati uygun değil.",
  "status": 409,
  "code": "appointment_overlap",
  "traceId": "example-trace"
}
```

## Authentication, sessions and linking (amendment)

All paths below use `/api/v1`. Credential responses are no-store; never echo passwords/hashes or tokens. Cookie authentication uses HttpOnly/Secure/SameSite, server expiry/security-version checks, and antiforgery + same-origin checks for every mutation, including login/logout. A supplied invalid bearer token is an error, never cookie fallback. Rate limits and precise session design are in [SECURITY_DESIGN.md](SECURITY_DESIGN.md).

| Method / path | Input / authentication | Output / rule |
| --- | --- | --- |
| GET `/auth/csrf` | Anonymous or authenticated, same-origin | Antiforgery request token + protected cookie; no user disclosure |
| POST `/auth/login` | `{username,password}` + CSRF | 200 safe user/session summary and session cookie; restricted summary if password change required; generic 401 for unknown/wrong/inactive/locked, 429 for throttling |
| POST `/auth/entra/session` | Valid Entra bearer token + CSRF; no username/role fields | Validate claims/scope, existing link, active status, token cutoff; create bound Entra application session; unknown/unlinked/inactive ->generic denial, no auto-provisioning |
| GET `/auth/me` | Valid local cookie or Entra cookie+token | `{id,username,displayName,role,isActive,mustChangePassword,authMethod,sessionExpiresAt}`; no hash/Entra claims/clinical totals |
| POST `/auth/logout` | Current session + CSRF (expired session may clear cookie idempotently) | 204 revoke current session, expire cookie; client clears data and MSAL state |
| POST `/auth/change-password` | `{currentPassword,newPassword,confirmPassword}` + session/CSRF | 204 hash replacement, clear mandatory-change flag if appropriate, revoke all sessions; require fresh login. Restricted mandatory-change session allowed only here/me/CSRF/logout |
| POST `/auth/reauthenticate` | `{password}` + active session/CSRF | 204 short server-side recent-local-proof marker, no new access role |
| POST `/auth/link-entra` | Active session + recent local proof + CSRF; validated Entra token in dedicated credential header/body over HTTPS, redacted | 204 explicit unique link; no raw user-supplied claims accepted; UI confirms selected identity, conflict 409. Link proof token never logged/persisted |

Link proof is not an alternate authentication header: authenticate the existing session using its normal method first, then independently validate the explicitly named `accessToken` proof field for linking. Existing Entra sessions still supply their normal Authorization token; mismatches never replace the actor. A brief link proof is discarded after verification. Microsoft PKCE occurs through MSAL; ID tokens are not accepted as API credentials.

Credential-bearing login/change/reset/create/reauth/link requests are an explicit exception to stored generic idempotency receipts: **never persist request bodies or password-derived request hashes**. Do not automatically retry ambiguous credential mutations. User creation uses atomic username uniqueness; after a timeout reconcile safe account metadata and require a fresh explicit action if needed. Password reset after a lost response requires a fresh admin action, not replaying/returning the temporary password. No If-Match is needed for login/logout/self password change; current-password proof plus directory concurrency checks protect the latter. Administrative edits/reset/status require target If-Match and recent reauthentication.

## Administrator user management

| Method / path | Input | Output / authorization |
| --- | --- | --- |
| GET `/admin/dashboard` | Administrator | `{totalUsers,activeUsers,inactiveUsers,generatedAt}` across application accounts; no clinical totals |
| GET `/admin/users` | search prefix, role?, isActive?, paging | UserSummary list: id,username,displayName,role,isActive,createdAt,updatedAt,etag |
| POST `/admin/users` | `{username,displayName,password,confirmPassword,isActive}` | 201 safe UserSummary; server fixes role=Orthodontist, mandatory strong-password change; no patients/fixtures. Reject any role/security/owner input |
| GET `/admin/users/{id}` | Administrator | Account metadata only, never password/hash/session/clinical content |
| PUT `/admin/users/{id}` | `{username,displayName}`, If-Match | Update metadata/reservation atomically; role immutable; target Orthodontist or current Administrator's own account |
| POST `/admin/users/{id}/reset-password` | `{temporaryPassword,confirmPassword}`, If-Match | 204; Orthodontist target only, strong temporary hash, 24h expiry, force change, increment securityVersion and revoke both-method application sessions |
| POST `/admin/users/{id}/status` | `{isActive}`, If-Match | Target Orthodontist or own account; revoke sessions/preserve data on disable; reject last-active-admin deactivation atomically |

Orthodontists receive 403 from all admin endpoints. Administrators receive 403 from all clinical endpoints, including preferences/categories/dashboard/read-url/reconcile. `/auth/change-password` works for both roles and is the only administrator self-password path. Account lookup/role claims never authorize patient access. Admin role creation, hard delete, impersonation and public bootstrap/reset endpoints do not exist. All account mutations create protected minimal audit entries. Non-credential metadata/status commands retain the normal idempotency convention; directoryGuard enforces username/link/last-admin invariants atomically.

## Clinical patient, category and preferences endpoints

| Method / path | Input | Output / rule |
| --- | --- | --- |
| GET `/patients` | `search?`, `treatmentStatus?`, `categoryId?`, `archived=false`, `warningFilter=all|withWarnings|withoutWarnings`, `sort=displayName|activeWarningCount`, `direction=asc|desc`, paging | PatientSummary with derived activeWarningCount; combine filters and sort full matching set before pagination; no notes/contact/warning reasons |
| POST `/patients` | PatientWrite | PatientDetail; initial archivedAt null |
| GET `/patients/{id}` | — | PatientDetail or non-disclosing 404 |
| PUT `/patients/{id}` | PatientWrite | Updated detail; archived patient edit requires restore except resolving existing child work |
| POST `/patients/{id}/archive` | `{}` | Archived detail; no cascaded child status change |
| POST `/patients/{id}/restore` | `{}` | Restored detail |
| GET `/patients/{id}/timeline` | paging, `types?` allowlisted | Chronological appointment/procedure/review/status events, sorted eventAt DESC then stable ID; hydration owner-scoped |
| GET `/categories` | `kind=treatment|procedure`, `includeArchived=false` | Owner/system-default list |
| POST `/categories` | `{kind,name}` | New custom Category |
| PUT `/categories/{id}` | `{name}` | Same ID; unique active normalized name within kind |
| POST `/categories/{id}/archive` | `{}` | Existing references retained; system “Diğer” fallback cannot be archived |
| POST `/categories/{id}/restore` | `{}` | Reject active name collision with 409 |
| GET `/preferences` | — | Fixed locale/timezone and defaultReminderOffsetsMinutes |
| PUT `/preferences` | `{defaultReminderOffsetsMinutes:[1440,60]}` | Existing appointments unchanged; applies to new forms only |

`PatientWrite = {displayName, contact?: {phone?: string,email?: string}|null, treatmentStartDate, treatmentCategoryId, treatmentStatus, clinicalNotes?: string}`. `PatientDetail` adds `id,createdAt,updatedAt,archivedAt,etag,activeWarningCount,countsRevision`; no ownerKey. Summary includes id/displayName/status/category display label/start date/archive/etag and derived activeWarningCount. Count is read-only, never a PatientWrite field. `Category = {id,kind,name,isSystem,archivedAt,etag}`. Default categories/preferences may be initialized by scoped idempotent `POST /preferences/initialize` with `{}`; no patient/warning is created. Reads never silently create synthetic records.

Timeline cursor is an opaque owner-bound composite over merged typed streams; retrieve enough items from each stream and retain each stream's continuation to avoid dropping events. A simpler first implementation may return bounded per-tab histories with separate cursors and a clearly labeled combined recent timeline; do not claim complete history if truncated. Final acceptance requires access to every historical item through paging.

## Patient warnings

All warning paths require an active Orthodontist with the patient's server-derived appUserId workspace; Administrator ->403, foreign/missing parent/warning ->404. Warning category codes and text limits are BR-13, independent of treatment/procedure category CRUD. No automatic create path is called by no-show or any other event. Existing clinical actions are never blocked because a patient has warnings.

| Method / path | Input | Output / rule |
| --- | --- | --- |
| POST `/patients/{patientId}/warnings` | `{category,customReason?: string,note?: string}`, Idempotency-Key | 201 `{warning,activeWarningCount,countsRevision,countStatus,generatedAt}`; creates one manual active warning; archived parent ->409 `patient_archived` |
| GET `/patients/{patientId}/warnings` | `status=all|active|withdrawn`, paging | History envelope with warning items ordered createdAt DESC,id DESC plus derived activeWarningCount/countsRevision; no total/history cap |
| POST `/patients/{patientId}/warnings/{warningId}/withdraw` | `{reason?: string}`, If-Match, Idempotency-Key | 200 same mutation envelope; active→withdrawn, UTC timestamp/reason preserved; read/withdraw permitted on archived patient |
| POST `/patients/warning-counts/query` | `{patientIds:[UUID...]}` (1–100 distinct requested IDs) | Read-only 200 `{items:[{patientId,activeWarningCount}],countsRevision,generatedAt}`; batch-validate ownership, any foreign/absent ID ->404 for whole request; no partial leakage |

`PatientWarning = {id,patientId,category,customReason?,note?,createdAt,updatedAt,status,withdrawnAt?,withdrawalReason?,etag}`. Server-owned status/owner/time/count fields in create requests ->400; invalid category/custom pairing/status ->400; missing/stale withdrawal precondition ->428/412. Same key returns the same logical mutation without a second effect, but recounts current totals. A fresh command using current ETag for an already withdrawn warning returns its unchanged result only if the reason is unchanged; otherwise 409 `warning_already_withdrawn`. An old ETag remains 412. No PUT/edit, reactivate or DELETE warning route.

The counts query is a POST **read operation**, not a mutation: no If-Match/idempotency receipt, but authentication, role/ownership, CSRF/same-origin and request-size/rate controls apply. Never log its patient-ID body. Request batch size is not a limit on stored warnings; clients can batch larger displayed sets. Patient profile/list/search and appointment/upcoming/procedure/review responses enrich each displayed patient's summary with `{id,displayName,activeWarningCount}` from the same batch counting service; envelope `countsRevision` guards stale responses. History/detail alone carries notes/categories. No per-row API/database fetch for dots.

`activeWarningCount` is a non-negative derived integer on a complete successful read. Count-based patient filtering/sorting follows [DATA_MODEL.md](DATA_MODEL.md), including zeros, stable ties and whole-result ordering before paging. A valid cursor with changed revision ->409 `list_changed`; refresh page one preserving filters. Malformed/wrong-owner/filter cursors remain 400. If a read fails, report an error, not zero. If create/withdraw **committed** but the post-commit count read fails, return the confirmed warning with `activeWarningCount:null`, `countsRevision:null`, `countStatus:unavailable`; mark count unavailable and retry counts, never repeat a non-idempotent issue or claim rollback. Normal mutation countStatus=ready and revision allow all displayed name indicators to update immediately. Shared client summary keys include appUserId and patientId and are cleared on logout/account switch.

## Clinical appointments

| Method / path | Input | Output / rule |
| --- | --- | --- |
| GET `/appointments` | required `from,to` (max 93-day window), optional patientId/status, paging | All appointments intersecting window; include starts before from if end > from; same source for day/week/month |
| POST `/appointments` | AppointmentWrite | Appointment; atomic overlap validation |
| GET `/appointments/{id}` | — | Appointment plus same-patient procedure summaries |
| PUT `/appointments/{id}` | AppointmentWrite | Content/reschedule update; scheduled revision advances for time/duration/reminder changes; old slot survives failed edit |
| POST `/appointments/{id}/status` | `{status}`; reopening also `{startAt,durationMinutes}` | Appointment; independent of procedures; planned resumption repeats slot/date validation |

`AppointmentWrite = {patientId,startAt,durationMinutes,purpose,notes?: string,reminderOffsetsMinutes: number[],sameDayReminderTime?: HH:mm|null,customReminderAt?: offsetQualifiedInstant|null}`. Initial status planned. Patient cannot be changed once linked procedures exist; otherwise validate new patient ownership/archive. Response adds id/endAt/status/scheduleRevision/createdAt/updatedAt/etag. All allowed transitions are as BR-03; no-show before end and completion before start ->409 `invalid_status_transition`. An overlap response need not disclose another patient's identity. Duplicate submission must create only one slot/appointment.

All appointment projections (calendar list, detail, patient history and dashboard upcoming list) include:

`linkedProcedures: {id,procedureCategoryId,name,scope,selectedTeeth,status,reviewPending}[]`. It is an owner-scoped join over current procedures and categories, batched for lists; never a stored duplicate. Empty array means no association. Update `appointmentId` through PUT to reassign; detaching is rejected. Null is retained only when editing a previously unlinked legacy record. Each relationship must belong to the same patient/workspace. Appointment status never changes procedure/review status.

The two new nullable reminder fields are backward-compatible with existing stored appointments and old clients. Same-day time is strict HH:mm on the appointment’s Istanbul calendar date; custom time requires an explicit offset. Reject either value at or after start with 400. Schedule revision advances when either value changes. Equal-time candidates use stable ordering; only the latest reached configured threshold is effective, with persisted read/dismissal keys preserved. Existing offset reminder keys do not change.

## Procedures, odontogram and review

| Method / path | Input | Output / rule |
| --- | --- | --- |
| GET `/procedures` | optional patientId, categoryId, status, tooth (FDI), plannedFrom/plannedTo, completedFrom/completedTo, paging | ProcedureSummary list; null appointment only for preserved legacy data; completed range uses inclusive-from/exclusive-to instants for completion-history filters |
| POST `/procedures` | ProcedureWrite | ProcedureDetail, initial planned and no pending review |
| GET `/procedures/{id}` | — | Detail; paged history/attachments loaded separately |
| PUT `/procedures/{id}` | ProcedureWrite | Does not change status/review; patient immutable after creation |
| POST `/procedures/{id}/status` | `{status,completedAt?: instant}` | Current completion and history updated atomically; timestamp allowed only for completed |
| GET `/procedures/{id}/history` | paging | Status/correction events and separately typed review events |
| PUT `/procedures/{id}/review-request` | `{pending:true|false}` | Procedure with current review summary; pending true twice is a no-op |
| POST `/procedures/{id}/review-shown` | `{cycleId,notes?: string}` | Current cycle closed, `shown` event appended; no supervisor approval claim |
| GET `/procedures/{id}/reviews` | paging | Complete append-only ReviewEvent history |
| GET `/reviews/pending` | optional patientId, paging | Patient/procedure/category/selected teeth/requestedAt/current cycle/etag; oldest first |

`ProcedureWrite = {patientId,appointmentId: UUID,procedureCategoryId,scope: wholeMouth|selectedTeeth,selectedTeeth: number[],clinicalNotes?: string}`. New work requires an owned same-patient appointment; missing/null IDs return 400 `appointment_required`, foreign/missing references 404, and cancelled/no-show destinations 409 `appointment_unavailable`. Legacy unlinked edits may retain null; linked records cannot detach. `plannedDate` is server-owned and rejected in write DTOs. Only the create request uses patientId as a new relationship; update must retain it. Response adds id/status/completedAt/review/createdAt/updatedAt/etag, derived `plannedDate` and `appointment: {id,startAt,status}|null`. Planned/in-progress dates derive from the appointment’s Istanbul date; scheduling changes update stored pending dates and ETags within the appointment transaction. Completed/cancelled dates remain snapshots. Completion/reopening uses the existing actual-time/history rules. `ReviewEvent = {id,procedureId,cycleId,action,occurredAt,notes?,recordedBy: orthodontist}`. `review-shown` must match current pending cycle and ETag; old-cycle actions ->409 `review_cycle_changed` (or 412 when already stale). No destructive review history edit endpoint.

Odontogram is a selection component, not an independent diagnosis endpoint. The existing-procedure list filtered by patient and tooth supplies its history section. `wholeMouth` is never encoded as all 32 selected teeth; API rejects inconsistent scope/selection pairs with 400 `invalid_tooth_selection`.

## Reminders and dashboard

| Method / path | Input | Output / rule |
| --- | --- | --- |
| POST `/reminders/refresh` | `{}` | `{generatedAt, unreadCount}` after bounded idempotent reconciliation; owner identity only |
| GET `/reminders` | `filter=unread|all|dismissed`, paging | Effective reminder summaries, stable ID, etag, safe local navigation target |
| PATCH `/reminders/{id}/state` | `{isRead?: boolean,dismiss?: true}` | Persisted state; dismiss implies read, cannot recreate the source |
| GET `/dashboard` | — | Actual-data summary and bounded lists (nearest 5 per list) with generatedAt/timeZone |

`ReminderSummary = {id,kind,sourceType,sourceId,dueAt,isRead,isDismissed,patientDisplayName?,label,etag}`; no clinical notes/contact. Read/dismiss does not alter appointment/procedure records. Refresh commits through the adapter publication protocol; see DYNAMODB_MIGRATION.md for multi-batch atomicity.

`Dashboard = {generatedAt,timeZone,activePatientCount,todayAppointmentCount,todayStatusCounts,completedProcedureCount,completedProcedurePeriod:{fromDate,toDate},pendingReviewCount,upcomingAppointments:[],pendingReviews:[],upcomingReminders:[]}`. All counts can validly be zero. Failed constituent queries return a clear failure or explicitly marked partial section; never fill failed counts with invented zeros.

Quota API paths are intentionally unmapped (404); `/dashboard` no longer returns `quotaProgress`, and reminder refresh never emits quota candidates. Legacy quota/state records are untouched and unavailable to clinical UI.

## Private image workflow (production AWS API)

| Method/path | Actual behavior |
| --- | --- |
| POST /patients/{id}/attachments/authorize | CloudUploadInput category/procedureId/contentType/sizeBytes/sha256; returns attachment and exact five-minute S3 POST form |
| POST /patients/{id}/attachments/upload | Existing raw-byte compatibility route; full 5 MB production UI uses direct S3 because of Lambda payload overhead |
| GET /patients/{id}/attachments and /attachments/{id} | Owned metadata and persisted processing status |
| GET /attachments/{id}/content-link | JSON url/expiresInSeconds=60; validates current user, owner, parent, ready state and exact S3 version |
| GET /attachments/{id}/content | Cloud redirect to authorized signed URL; local mode streams private bytes as before |
| POST /attachments/{id}/reconcile | Deadline/lease reconciliation; caller cannot provide trusted result data |
| DELETE /attachments/{id} | Durable tombstone before all-version private object cleanup; retries cannot resurrect deleted files |

All clinical role, owner, ETag and command-receipt rules remain. Browser POST success does not mean processed/ready. Images are JPEG/PNG, at most 5,000,000 bytes and bounded decode dimensions. The direct upload uses no API Authorization header or cookies. The old separate Azure-to-AWS internal bridge is retired: the same .NET API now runs on AWS. No /internal/uploads interface is deployed or required.

## Synthetic examples and test boundaries

Use fixtures such as `Demo Hasta 001`, category constants and frozen clocks. Cover absent/foreign parents, ETags and replays under two independent orthodontist appUserIds, plus an Administrator denied clinical access. Identity tests use ephemeral generated passwords, never the provided initial credentials. Normal hosting fails closed without configured stores and valid local/Entra session policies; no `X-User-Id` shortcut. Test-only handlers/frontend fixtures do not prove real cloud Entra, DynamoDB, IAM or secure initialization. Phase 1 remains historical; current implementation evidence is in PHASE_3C_VERIFICATION.md.
