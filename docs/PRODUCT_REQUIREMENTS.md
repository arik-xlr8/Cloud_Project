# Tooth Fairy product requirements

Phase 3C platform update: the approved product/UI below is preserved. Azure Blob and AWS .NET Lambda/DynamoDB replace the retired F1/Cosmos infrastructure proposal; see [current architecture](ARCHITECTURE.md) and [public verification summary](../README.md#verification-and-evidence). No application cloud deployment is claimed.

Current local baseline: **Phase 2.5, December 7, 2026**. The owner’s Phase 2.5 brief supersedes conflicting Phase 1/2 requirements. Local implementation and verification are recorded in [public verification summary](../README.md#verification-and-evidence); cloud designs below remain proposals, not deployed functionality.

## Purpose, actor and scope

Tooth Fairy is an orthodontic practice management and treatment tracking application with two application roles: **Orthodontist** and **Administrator**. Local username/password and mandatory Microsoft Entra ID coexist. Both resolve to an immutable internal `appUserId`; each orthodontist owns an independent workspace. Administrators manage accounts, not clinical data. Patients and supervisors have no accounts/portals. There is no public registration or shared clinical workspace. This amendment supersedes the earlier Entra-only/orthodontist-only identity assumptions; all clinical rules remain unchanged.

All application text, validation, empty/loading/error states and accessible labels will be Turkish. Source identifiers/API enums and academic documentation remain English. Use `tr-TR` formatting and `Europe/Istanbul` for displayed dates/times. **Only synthetic patient data and synthetic image assets are permitted**, including fixtures, screenshots and recordings. The application organizes work; it does not diagnose, interpret X-rays or recommend treatment.

Included: dashboard; patients and manually managed patient warnings; daily/weekly/monthly appointments; procedures; permanent-dentition selection; self-recorded supervisor review; in-app reminders; private JPEG/PNG attachments with real S3-event thumbnail generation; preferences; required cloud/auth/analytics/IaC/CI evidence. The patient-warning amendment supplements the existing branding, dual authentication and account-only administration design.

Excluded: payments, billing, invoices, prescriptions, patient/supervisor accounts, AI analysis, DICOM, OCR, automated diagnosis/treatment, email/SMS/push notifications, native mobile apps and hospital integrations. Do not silently remove approved MVP views to meet the deadline; reduce polish or seek explicit scope revision.

## Approved user stories

| ID | As a user of the permitted application role, I want to… | Required behavior / acceptance group |
| --- | --- | --- |
| DT-01 | See current work at a glance | Actual-data dashboard, upcoming work and quick actions; AC-DASH |
| DT-02 | Maintain and find patient records | Create/edit/search/filter/profile/archive/restore/history; AC-PAT |
| DT-03 | Manage my calendar | Day/week/month views, create/reschedule/cancel/complete/no-show, no active overlap; AC-APT |
| DT-04 | Track work per patient | Configurable procedure types, independent status, required same-patient appointment for new work and optional attachments; AC-PROC |
| DT-05 | Select teeth clearly | 32 FDI teeth, single/multiple/whole-mouth modes, keyboard access; AC-TOOTH |
| DT-06 | Remember what to show my supervisor | Toggle request, withdraw, mark shown and re-flag with history; AC-REV |
| DT-07 | SUPERSEDED — procedure quotas removed by the owner in Phase 2.5 | No active UI/API/reminder/service; preserve inactive legacy records; AC-25-07 |
| DT-08 | See reminders when using the app | Persisted read/dismiss state, no repeated duplicates, no background delivery claim; AC-REM |
| DT-09 | Attach synthetic images privately | Authorized JPEG/PNG upload, S3 event, thumbnail, status and controlled read; AC-ATT |
| DT-10 | Keep records private | Valid local session or Entra token/session, internal identity, active status, backend role and ownership everywhere; AC-OWN/AUTH |
| DT-11 | Adjust basic preferences | Reminder offsets, reusable procedure/treatment categories; Turkish/Istanbul fixed in MVP; AC-PREF |
| DT-12 | Demonstrate the complete academic system | Real cloud integration, GA4-safe custom event, remote state, OIDC delivery and persistence; AC-CLOUD |
| DT-13 | Sign in and manage my credentials | Turkish local/Microsoft login, logout, password change and explicit external linking; AC-AUTH |
| DT-14 | Administer accounts without seeing clinical data | Account-only dashboard, search/create/edit/reset/activate/deactivate; no role escalation; AC-ADMIN |
| DT-15 | Initialize the two approved accounts securely | Interactive password input, hashes only, Turkish usernames, public deployment password gate; AC-INIT |
| DT-16 | Record and withdraw patient warnings | Manual owner-only warnings, preserved history, exact active counts, shared indicators and patient filtering/sorting; AC-WARN |

Detailed executable-style scenarios are in [ACCEPTANCE_CRITERIA.md](ACCEPTANCE_CRITERIA.md). The following engineering defaults complete the design without adding new product modules; they may be refined during approved implementation with matching contract/test updates.

## Business rules

### BR-01 — Identity and ownership

Derive `ownerKey = appUserId` exclusively from the server-resolved active application identity after authentication. Local sessions identify that user; validated Entra `(tid,oid)` maps through an explicit external-identity link to the same user. Never derive ownership from a username/email or accept it from a DTO/query/object key/UI. Require Orthodontist role for all clinical endpoints and validate every relationship in that workspace. Foreign IDs return non-disclosing 404; Administrator access to any clinical endpoint returns 403, even with a valid token. Dashboard/search/history/reminder totals and preferences are also isolated. An Entra directory role never grants an application Administrator role.

### BR-02 — Patients and categories

Require `displayName` (2–100 trimmed characters; a synthetic reference such as `Demo Hasta 001` is sufficient), treatment start date, treatment category and treatment status. Optional contact is an object with optional phone/email; it is excluded from demo fixtures by default. Clinical notes are optional, plain text, maximum 4,000 characters. No date of birth, national identity number or diagnosis fields are added.

Treatment statuses: `active` → “Aktif”, `onHold` → “Ara verildi”, `completed` → “Tamamlandı”. `archivedAt` is independent. Initial treatment categories: “Sabit ortodontik tedavi”, “Şeffaf plak tedavisi”, “Hareketli aparey tedavisi”, “Pekiştirme tedavisi”, “Diğer”. Allow simple custom names via the same category list; no category hierarchy.

Archive hides the patient from default active lists/counts and prevents **new** appointments, procedures, patient warnings or upload intents until restored. It does not delete records, cancel existing appointments, withdraw reviews/warnings or alter unrelated clinical records. Existing warnings remain readable/withdrawable; their counts/history are retained when archived patients are explicitly viewed. Existing child work can be resolved with ownership checks. No hard patient deletion in MVP. Category archive prevents new selection but retains references and labels in history; category rename does not change its stable ID or its historical references.

Patient search matches normalized display name/reference, not clinical notes/contact. Turkish-aware casing must handle I/İ/ı/i consistently; document the same normalization for query and storage. Date-only treatment start cannot be later than today's Istanbul date. Store timestamps separately as UTC instants. Both category kinds retain their system “Diğer” fallback; it cannot be archived. Custom categories and all other categories follow the normal archive rule.

### BR-03 — Appointments

Require a patient, UTC start instant, integer duration (default 30, 5–240 minutes in 5-minute increments), purpose (1–120 characters), optional notes and optional reminders: zero/one/both offsets `[1440, 60]` minutes, nullable same-day local `HH:mm`, and nullable custom offset-qualified instant. UI entry uses Istanbul local time; reject invalid/offset-free instants, invalid calendar dates and impossible duration. New/rescheduled planned appointments cannot begin in the past; completed historical fixtures are separate test data, not a production backdoor.

Statuses: `planned` / “Planlandı”, `completed` / “Tamamlandı”, `cancelled` / “İptal edildi”, `noShow` / “Gelmedi”. Only `planned` reserves a slot. Two active intervals overlap iff `newStart < existingEnd && newEnd > existingStart`; touching endpoints are allowed. Exclude the appointment being edited, include all patients and dates in the owner's partition, and enforce the rule atomically against simultaneous requests. Rescheduling must preserve the old slot if the new slot fails validation.

Complete only once its start has arrived; mark no-show only after its end. Cancel is explicit. Reopening a terminal appointment means returning to planned, choosing a future valid slot and re-running overlap checks. Every start/duration/status/reminder configuration change advances its schedule revision. Completion never completes linked procedures. Linking a procedure requires its patient to equal the appointment's patient. No recurring series or drag-and-drop interaction is required; a dedicated routed edit/replan page handles rescheduling.

Calendar defaults to **Ay** on a first visit at every viewport. **Gün / Hafta / Ay** preserve the selected Istanbul date; **Bugün**, previous/next and query-state restoration are functional. Desktop month cells show compact appointment cards and overflow to a daily agenda. Mobile month cells show counts/dots and the selected-day agenda below. Entire event surfaces open appointment detail; empty cells select the day.

Appointment detail contains **Randevunun işlemleri**: all linked names, teeth/whole-mouth scope, independent status and pending review flag. Wide cards show a name plus count; narrow agendas show the count and link to full details. Turquoise identifies appointments; restrained indigo identifies associated procedures. Rename and reassign are projected from the authoritative procedure/category records on returning to the appointment/calendar. No duplicated scheduled event or copied procedure data is stored.

### BR-04 — Procedures and teeth

Initial types: “İlk muayene”, “Ortodontik kontrol”, “Braket uygulaması”, “Braket değişimi”, “Ark teli değişimi”, “Elastik kontrolü”, “Şeffaf plak teslimi”, “Şeffaf plak kontrolü”, “Aparey uygulaması”, “Braket sökümü”, “Retainer uygulaması”, “Pekiştirme kontrolü”, “Vaka sunumu”, “Diğer”. Support custom owner-scoped types; these are organizational labels only.

The December 7 appointment-workflow amendment requires patient, procedure category, scope and a same-patient, same-owner appointment for every new procedure. Start from appointment detail; save returns to that visit. The UI does not offer an independent planned-date field. New procedures derive their date from the appointment in Europe/Istanbul. Planned/in-progress dates follow appointment edits/replanning atomically; completed/cancelled snapshots and actual completion instants remain historical. Existing unlinked records are preserved and editable without inventing visits, and may be linked explicitly. Once linked, work cannot be detached. Cancelled/no-show appointments reject newly added or reassigned work and in-progress/completion actions until replanned. Statuses: `planned` / “Planlandı”, `inProgress` / “Devam ediyor”, `completed` / “Tamamlandı”, `cancelled` / “İptal edildi”. Completion sets `completedAt` to server UTC now; an optional explicitly entered actual completion instant may be in the past, no earlier than treatment start and never in the future. This supports historical work entry without inventing appointment completion.

Reopening or cancelling a completed procedure clears its current `completedAt`; preserve previous completion in a status-change history item. Re-completing creates a new current completion instant; count the procedure once. Procedure, appointment and review status do not cascade to each other, including cancellation.

`scope = wholeMouth` requires `selectedTeeth = []`; `scope = selectedTeeth` requires 1–32 unique valid permanent FDI integers. Single/multiple selection is a UI mode, not a second clinical field. Preserve the patient's right/left orientation specified in [UI specification](UI_UX_SPECIFICATION.md). Do not infer diagnoses, absent teeth, treatment choices or clinical status from a selection.

### BR-05 — Supervisor review

The exact switch label is **“Hocaya gösterilecek”**. Turning it on transitions inactive → pending, creating a new request/cycle ID and timestamp. Turning it off transitions pending → inactive and appends `withdrawn` history. The separate **“Gösterildi”** action transitions pending → inactive and records `shown` with timestamp and optional note. Repeated activation while already pending is a no-op, not another request. Repeated delivery of a command is idempotent.

Previously shown/withdrawn work can be flagged again with a new cycle. Keep all `requested`, `withdrawn` and `shown` events. “Gösterildi” applies only to the current pending cycle; a stale action must not close a newer cycle. UI wording: “Gösterildi olarak kaydedildi”; never “Hoca onayladı”. The authenticated orthodontist is the recorder, not a separately verified supervisor. Reviews can remain pending on completed/cancelled procedures and archived patients until explicitly resolved.

### BR-06 — Superseded quota tracking

The owner removed personal procedure targets in Phase 2.5. DT-07 and AC-QUOTA-01–05 are SUPERSEDED, not passed in the current release. Remove active navigation, forms, services, endpoints, progress projections and deadline reminders. Preserve existing quota documents and their reminder history as inactive legacy data. No migration deletes clinical or legacy records. Future cloud implementation excludes this feature.

### BR-07 — In-app reminders

Compute candidates from persistent owner-scoped data when the app opens or the user refreshes; no timer/service promises delivery while closed. Persist read/unread/dismissed state separately from source facts. Default appointment offsets are one day and one hour; allow none/one/both per appointment and preference defaults for new appointments.

**Aynı gün** uses the appointment’s Europe/Istanbul calendar date, with adjustable 08:00 default. For starts at/before 08:00, suggest 30 minutes before start, bounded by 00:00. Both same-day and custom times must be strictly before start (equality is rejected). For a 00:00 appointment no same-day earlier time exists; choose the previous-day/custom option. Custom reminders accept a time on the same date or an earlier date. **Hatırlatma yok** clears every option. Existing offsets and preferences remain compatible.

Upcoming reminder is eligible when its threshold has passed but start has not. If both thresholds have passed, display the nearest enabled threshold and supersede the older one. A dismissed daily reminder may legitimately be followed by a distinct one-hour reminder. A planned appointment past its end yields one overdue-follow-up reminder; never infer a no-show or invent a new appointment.

Pending reviews produce one reminder per review request cycle. Stable dedupe keys include source ID, kind, relevant source revision/cycle and offset. Refresh must not recreate or unread an existing item. Rescheduling creates a new schedule revision and resolves obsolete reminders. Completing/cancelling a source resolves ineligible reminders; do not erase the preserved user's dismissal history. Bell counts only effective, unread, undismissed candidates. Read and dismiss actions cannot mutate source clinical records.

### BR-08 — Attachments

JPEG/PNG only; **5 MB = 5,000,000 bytes** maximum (not 5 MiB). Categories: `before` / “İşlem öncesi”, `after` / “İşlem sonrası”, `xray` / “Röntgen”, `other` / “Diğer”. A category is a user label; no image interpretation is performed. Require patient; procedure is optional and must reference that patient. Patient selection/archive and relationship checks precede upload authorization.

Proposed demo safeguards: 20 non-deleted attachments/patient, 100/owner, 50 upload intents/owner/day; expired/failed attempts count for the daily rate limit. Pending uploads count toward storage slots until expiry/cleanup. Decode a single still image, at most 20 million pixels and 8,192 pixels per axis. Reject corrupt/mismatched/animated images. Generate an orientation-correct thumbnail with longest side ≤512px, no upscale, re-encoded JPEG on white background with metadata removed. Originals and thumbnails remain private. Thumbnail generation is an S3 ObjectCreated task, not HTTP processing. [Architecture](ARCHITECTURE.md) defines retries, manifests and trusted status.

### BR-09 — Dashboard, privacy and presentation

Derive active patient count from active, unarchived patients. Today's count includes non-cancelled appointments whose start is within today's Istanbul interval, with status breakdown; upcoming list includes only future planned appointments. Pending reviews use pending cycles regardless of procedure completion. Completed-procedure card shows current completed procedures completed in the displayed **current month**. Display nearest effective reminders only. Every card includes a clear date/range or status label; never show a fixture count as real data.

Empty account: zeros plus useful add actions. A failed request displays “Veriler yüklenemedi”; it must not masquerade as a zero-data account. Render list summaries without notes/contact, fetch details on demand, and clear caches on logout/account switch. No clinical payload, selected teeth, dates, patient IDs or sensitive URLs in telemetry. GA4 design is in [ANALYTICS_PLAN.md](ANALYTICS_PLAN.md).

### BR-10 — Application accounts and authentication

Initially exactly two active accounts: username **`<owner-clinician>`**, role **Orthodontist**; username **`<owner-admin>`**, role **Administrator**. Their temporary local demonstration passwords are supplied separately through secure interactive input or an approved secret provider; never record them in repository artifacts. The two owner accounts were initialized in Phase 2; Phase 2.5 preserves their hashes and data. Display names are required in the secure initializer; do not invent personal names. New clinical workspaces are empty (zero patients, warnings, appointments, procedures, reviews, reminders or images); initializing default categories/preferences adds no clinical records.

Usernames allow Turkish letters: NFC, trim outer whitespace, Turkish lowercase for canonical uniqueness (`I→ı`, `İ→i`), retain accents/dotted distinctions, no spaces/control/invisible characters. Allow 3–64 Unicode letters/digits or `.`, `_`, `-`; validate after normalization. Display preserves submitted NFC casing. Server normalization is authoritative; reserve canonical names atomically. Passwords are never case-folded, normalized or trimmed. No automatic account creation/linking from email/username match or first Microsoft login.

Local passwords use ASP.NET Core Identity's adaptive, versioned hasher; store hashes only. Production policy: 12–128 characters with upper/lowercase, digit and symbol; avoid username and known trivial values. Initial short demonstration credentials are permitted only by a separate loopback-only development initialization path, with demo/promotion-required markers. They can demonstrate the local application only in that isolated development host. The exception never changes the production validator or ships in the cloud artifact. Public startup/deployment fails with any demo-marked initial account or an incomplete bootstrap promotion marker. Later accounts with strong temporary passwords are restricted to replacement until changed, without blocking the entire service. Secure initialization/replacement is specified in [security design](SECURITY_DESIGN.md).

### BR-11 — Administration and account lifecycle

Only Administrator can list/search/filter users and see account-only totals (all roles, active/passive). User management exposes username, display name, role, active status and creation date, never passwords/hashes, sessions, external subject claims or clinical counts. Creation always assigns **Orthodontist** server-side; reject requested Administrator/owner/role escalation. Editing allows username/display name; activation is a separate guarded command. No role promotion, impersonation, hard account deletion or general administrator-creation UI/API. Both roles can change their own local password after current-password verification.

Admin resets an orthodontist's local password to a strong temporary value entered twice, requiring replacement at next local sign-in. It expires after 24h; deliver it separately in person, never via this app's notifications/logs/history. Reset cannot change Microsoft credentials. Changing/resetting credentials or deactivating increments the user's session/security version and invalidates prior application sessions for **both methods**. Mandatory-change users cannot bypass replacement via Entra. Deactivation blocks new login and further authorized API access, preserves clinical records, and reactivation does not revive old sessions. Requests authorized before deactivation and pre-issued S3 URLs have the documented in-flight/≤60s limit; no promise of retroactive recall.

The last active administrator cannot be deactivated, including concurrent attempts. MVP management of other administrators is unavailable; the administrator may edit their own username/display name and change their own password. Their own deactivation action is guarded by the last-active-admin rule. A locked-out sole administrator needs a separately authorized secure operator recovery procedure, not a public recovery endpoint. Administrative creation/edit/reset/activation/deactivation/link/security events produce minimal protected audit records without credential or patient content.

### BR-12 — Login/session and UI behavior

Login provides Tooth Fairy branding, “Kullanıcı adı”, “Şifre”, show/hide password, “Giriş Yap” and “Microsoft ile Giriş Yap”. Generic invalid-credential errors do not distinguish unknown, inactive, locked or incorrect accounts. Apply rate limiting, lockout, HTTPS, secure expiring server-validated sessions, logout and CSRF protection. Header shows authenticated display name and clear logout. Orthodontist navigation stays eight pages; administration has **Genel Bakış / Kullanıcı Yönetimi / Ayarlar / Çıkış Yap** with no clinical links. Backend policies, not navigation, enforce this separation.

Entra login must validate access-token signature/issuer/audience/lifetime/tenant/scope and find an existing explicit identity link. Unknown identities are denied, not auto-provisioned. A signed-in user can link Microsoft only after recent local password proof and validated Microsoft identity; uniqueness and user confirmation are required. Matching names/emails are never proof. Full session/revocation rules are in [security design](SECURITY_DESIGN.md).

### BR-13 — Patient warning management

Only the active authenticated **Orthodontist who owns the patient** may create, read or withdraw a warning, through either approved authentication method. Administrator has no warning access or warning totals in the admin dashboard. Use a server UUID, patientId, server-derived ownerKey/appUserId, category, optional note, server UTC createdAt, status `active|withdrawn`, nullable withdrawnAt and optional withdrawalReason. Creation is always active. Status/timestamps/ownership cannot be client-forged. No normal edit, restore or hard-delete endpoint; an erroneous warning is withdrawn and a new manual warning may be issued. History is retained, including the original category/note and withdrawal details.

| Stable category code | Turkish label |
| --- | --- |
| `missedAppointment` | Randevuya gelmeme |
| `poorOralHygiene` | Ağız hijyeni yetersizliği |
| `elasticNonAdherence` | Elastik kullanımına uyulmaması |
| `alignerNonAdherence` | Şeffaf plak kullanımına uyulmaması |
| `bracketOrApplianceDamage` | Braket veya aparey hasarı |
| `instructionNonAdherence` | Tedavi talimatlarına uyulmaması |
| `other` | Diğer |

For `other`, allow optional free-text `customReason` (1–120 trimmed characters when supplied); show “Özel uyarı nedeni”. It describes this warning, not a new reusable-category management module. Optional explanatory `note` ≤2,000 characters and withdrawal reason ≤1,000, plain text; empty optional text becomes null. Reject a customReason paired with another category. The seven defaults are fixed codes, independent of treatment/procedure category records. Optional text limits are input safeguards, **not a maximum number of warnings**. No arbitrary per-patient active/history quota, lifetime cap or automatic expiry is introduced; paginate history without discarding old records.

Warnings are **manual internal tracking**. Neither no-show, appointment completion, procedure status nor any other event creates one. They do not contact patients, create outbound notifications, block treatment/appointments, alter review status or automatically penalize the patient. Archive is an independent lifecycle rule, not a consequence of warnings. New warnings require an unarchived patient; history/withdrawal remain allowed after archive.

Withdraw changes active→withdrawn once, records server UTC timestamp/reason and preserves the record. Same idempotency-key retries produce no second effect; stale ETags fail safely. A fresh command against an already withdrawn record is a no-op only if it does not change the recorded reason; otherwise reject the attempted history overwrite. No decrement-only counter: `activeWarningCount` always derives from actual persisted warnings with status=active in the patient's owner partition.

### BR-14 — Indicators, count consistency and filtering

Immediately after a successful committed create/withdraw, update the shared patient-summary state and invalidate affected history/list/filter/sort queries. All currently rendered patient-name indicators in the same app session use that state; ignore older responses using the returned counts revision. Other tabs refresh on change invalidation/focus; closed sessions refresh when reopened. No server push service is required and no offline instantaneous-delivery claim is made. If count refresh fails after a committed mutation, retain the recorded mutation, show “Uyarı kaydedildi; sayı yenilenemedi.”/“Uyarı geri çekildi; sayı yenilenemedi.” and retry; never invent zero or undo a saved warning.

Use **min(count,5)** solid #DC2626 circles of 8–10px diameter next to the patient name, evenly spaced and vertically centered, no text inside or animation. For count>5 show `+{count-5}` after five circles (6→+1, 8→+3); zero shows no circles. Exact accessible count text/tooltip is “{count} aktif uyarı”, independent of color. Indicators appear in patient list/profile/search, appointment calendar/upcoming lists, procedure lists and supervisor-review list; do not expose warning notes/categories in these compact summaries.

Patient filters: “Tüm hastalar”, “Uyarısı olan hastalar” (count>0), “Uyarısı olmayan hastalar” (count=0), combinable with existing filters. Sort count ascending/descending with deterministic name/ID tie-breaks. Apply warning filter/sort to the **entire matching patient set before pagination**, not just one displayed page. Count retrieval is batched by distinct patient IDs; no per-row database request. The data/API documents define the bounded query strategy and stable pagination without an independently editable/stored warning counter. Counts, categories, notes, reasons and warning IDs never go to GA4/log bodies; test/demo data stays synthetic.

## Delivery priorities and constraints

P0: identity/ownership foundations, patients/manual warnings, procedures/odontogram, scheduling conflict rules, review cycles. P1: required calendar views, shared warning indicators and count filtering/sorting, reminders, responsive Turkish dashboard/settings and synthetic attachment UI. Cloud-critical track: private upload/event/thumbnail + Entra + persistence + OIDC + GA4 evidence. All remain MVP requirements; priorities are implementation order, not permission to omit features.

Keep one Angular app and one ASP.NET API; use small domain services and one storage boundary, not microservices/CQRS/event buses. The two Lambda responsibilities are required by upload authorization/event processing. See [roadmap](PROJECT_ROADMAP.md) for complexity estimates, dependencies, Phase 2 test-only data strategy and scope gates.

## Phase 2.5 presentation and navigation contract

Normal UI omits repetitive academic/synthetic/development instructions; synthetic-only restrictions remain binding for development, fixtures and demonstration. Validation, meaningful errors and privacy boundaries remain. Use shared turquoise/indigo design tokens and an accessible 46×28 px switch with 22 px white thumb, 180 ms transition, keyboard operation and reduced-motion support. The exact review label remains “Hocaya gösterilecek”; existing review cycles/history remain independent of clinical status.

Mobile bottom navigation: Genel Bakış, Randevular, Hastalar, İşlemler, Daha Fazla. The latter exposes Hoca Kontrolü, Hatırlatıcılar, Ayarlar and Çıkış Yap. Administrators retain account-only destinations. Full relevant rows/cards support pointer and Enter; nested actions do not trigger row navigation.

Creation, edit, detail, warning, review, attachment, category and administrator management use real Angular routes on mobile (also reused on desktop). Provide back/cancel, loading/errors and role/ownership checks on direct links. The December 7 owner follow-up removes unsaved-edit prompts for navigation, refresh and closing; saving remains explicit. Save replaces a new form or returns to its existing detail history entry. Browser back/forward restores list filters, calendar date/view and in-memory scroll positions. Direct-entry back has a useful parent fallback. Native necessary browser dialogs/file pickers remain allowed. No application modal simulates a page.

Verify actual rendered pages at 320×568, 360×800, 390×844, 430×932, 768×1024, 1366×768 and 1920×1080. Verify no accidental page overflow, mobile action access, safe-area padding, single-column forms and readable cards. Physical iPhone/Android gestures and assistive technology require explicit manual acceptance; browser automation is not physical-device evidence.
