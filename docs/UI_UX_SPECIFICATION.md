# Tooth Fairy UI/UX specification

Phase 3C platform update: the approved product/UI below is preserved. Azure Blob and AWS .NET Lambda/DynamoDB replace the retired F1/Cosmos infrastructure proposal; see [current architecture](ARCHITECTURE.md) and [public verification summary](../README.md#verification-and-evidence). No application cloud deployment is claimed.

Current local specification: **Phase 2.5, December 7, 2026**. This replaces conflicting Phase 1 wireframes and Phase 2 modal/quota behavior. See [public verification summary](../README.md#verification-and-evidence) for observed results; cloud authentication/integration remains future work.

## Visual system

Use the original tooth/logo and repository SVG icons, local sans-serif stack, white surfaces and restrained shadows. Do not introduce a UI framework, remote fonts, copied artwork or decorative gradients. Source tokens and responsive component rules are centralized in `frontend/src/refinements.css`, layered over the existing layout stylesheet.

The owner-requested dark appearance is controlled by **Ayarlar → Görünüm → Koyu tema**, available to both roles. `frontend/src/themes.css` changes backgrounds, text, borders and supporting surfaces while retaining the aquatic primary/accent colors and original image pixels. The browser-local choice applies before first paint and persists through navigation, reload and logout. Light is the default; unavailable browser storage must not prevent switching during the current session. Reminder defaults use two distinct, vertically spaced switch rows with a separate save action.

| Token | Value / use |
| --- | --- |
| Primary | #0F766E: text-on-button contrast; #0D9488 accent/active switch |
| Secondary turquoise | #14B8A6; #CCFBF1 light surface |
| Secondary indigo | #6366F1; #4338CA text; #EEF2FF surface for associated procedures |
| Background / surface | #FFFFFF / #FFFFFF; the workspace and cards share a white background |
| Dark background / surface | #121B1E / #121B1E; text #E5F2F2, muted #A5B8BC, links #5EEAD4 |
| Text / secondary | #183B40 / #64748B |
| Warning / success | #DC2626 / #16803C; amber reserved for pending states |
| Corners | 12 px cards; 10 px controls |
| Controls | Generally 44 CSS px minimum touch height; visible focus, hover, active, disabled and pending states |
| Switch | 46×28 px pill, 22 px white thumb, 180 ms transition, light-gray inactive and turquoise active track |

Primary, outline/secondary, quiet, destructive and icon buttons share consistent typography and spacing. The calendar view selector has a clear selected segment. Forms have associated labels, required/invalid states and actionable inline errors. Reduced-motion disables transitions/animations. Do not use red for ordinary linked procedures. Do not remove meaningful accessibility labels, errors or empty states while simplifying copy.

Normal screens omit academic/synthetic-only instructions and implementation terminology. Synthetic-only restrictions remain in product/security documentation, fixtures, tests and demonstration procedures. This UI cleanup does not authorize real patient data.

## Layout and navigation

Desktop retains its sidebar; medium tablet width uses the existing compact icon rail. At mobile widths below 768 px, use a fixed bottom navigation with safe-area padding and content clearance. The header shows the brand and reminder bell. Mobile bell opens the reminder page; desktop may use a lightweight reminder preview. The bottom bar does not replace browser history.

Top-level destinations omit visible page titles, introductory slogans and repeated descriptions; retain a visually hidden level-one heading for assistive navigation. Patient identities, form titles, calendar periods and section headings remain visible. Creation actions sit at the right of the relevant card's top toolbar. Search inputs are compact, with filters wrapping below on narrower screens; the overview retains its date and quick actions in a compact card toolbar.

| Orthodontist destination | Route | Primary mobile destination |
| --- | --- | --- |
| Genel Bakış | `/overview` | Yes |
| Randevular | `/appointments` | Yes |
| Hastalar | `/patients` | Yes |
| İşlemler | `/procedures` | Yes |
| Daha Fazla | `/more` | Yes |
| Hoca Kontrolü | `/reviews` | Through Daha Fazla |
| Hatırlatıcılar | `/reminders` | Through Daha Fazla / bell |
| Ayarlar / Çıkış Yap | `/settings` / session action | Through Daha Fazla |

Administration has account-only overview, users, settings and More destinations under `/admin`. Clinical navigation never appears for an administrator. Quota tracking is absent from all navigation and screens; historical records remain inactive in storage.

Mobile forms use one column and readable inputs; dense desktop tables become wrapping cards. Avoid page overflow, clipped actions and unnecessary nested scrolling. Native date/time input presentation follows the browser locale; displayed application dates use Turkish and Istanbul. The odontogram and patient tab strip may have intentional contained scrolling, without widening the page.

## Genuine routed workflows and history

All ordinary create/edit/detail/management workflows use Angular Router pages on mobile and desktop. `tf-workflow` is a shared content frame, not a dialog, overlay or focus trap. Each has a title, visible back action, content/form, applicable save/cancel, loading and validation states.

| Family | Routes |
| --- | --- |
| Patient | `/patients/new`, `/patients/:id`, `/patients/:id/edit`, `/patients/:id/archive` |
| Warning | `/patients/:id/warnings/new`, `/patients/:id/warnings/:warningId`, `/patients/:id/warnings/:warningId/withdraw` |
| Attachment | `/patients/:id/attachments/new`, `/patients/:id/attachments/:attachmentId`, `/patients/:id/attachments/:attachmentId/remove` |
| Appointment | `/appointments/new`, `/appointments/:id`, `/appointments/:id/edit`, `/appointments/:id/replan` |
| Procedure/review | `/procedures/new`, `/procedures/:id`, `/procedures/:id/edit`, `/procedures/:id/complete`, `/procedures/:id/review` |
| Category | `/settings/categories/new?kind=...`, `/settings/categories/:id/edit?kind=...` |
| User management | `/admin/users/new`, `/admin/users/:id`, `/admin/users/:id/edit`, `/admin/users/:id/reset`, `/admin/users/:id/status` |

Entering a workflow adds a genuine browser history entry. Back/cancel returns to the previous page where return state exists, otherwise to a sensible parent. New saved forms are replaced by their detail; an edit entered from the same detail returns to that existing entry. Browser back/forward restores query-based filters/date/view and in-session scroll. An outgoing asynchronous request must never modify the new route’s query string. Direct links still invoke authentication/role guards; backend validates ownership regardless of route.

Per the December 7 owner follow-up, navigating away, going back, refreshing or closing a form does not show an unsaved-change confirmation. Edits persist only through explicit save actions; removing the prompt does not introduce autosave. Use a dedicated page for warning withdrawal, image removal and account status confirmation. Never place passwords or clinical form content in history state or URLs.

## Click surfaces and accessibility

Entire patient, appointment, procedure, review and relevant reminder/warning rows/cards open their detail/source. Semantic links or a focusable link-equivalent directive support Enter and visible focus. Nested links, buttons, inputs, selects and switches keep their own actions; completing, cancelling, opening menus or changing review state must not accidentally open the parent row.

Patient-name links remain usable. Warning circles are a separate accessible link to the warning section. Up to five red circles plus `+N` show exact active counts; focus/hover exposes the exact Turkish count, Escape hides the tooltip, touch opens history. Counts come from the shared owner-scoped revision-aware summary store and are never editable counters. Do not reduce warning data to a fixed record cap.

## Authentication and administration

Login is a centered responsive Tooth Fairy card with username, password, visibility button and Giriş Yap. Permit password managers/paste; do not prefill credentials or expose existence/inactive/lockout details. Disable duplicate submits and clear the failed password. Microsoft login states that it is not configured locally; no fake token or account linking is presented. Future real Entra linking follows the separate security specification.

Route authenticated users by server role, and mandatory-change users to `/account/change-password`. Password change revokes sessions, clears cached clinical data and returns to login. Logout is available to both roles. Administrators see only account totals and account records. User creation fixes the role to Orthodontist; new workspaces start empty. Creation/reset uses empty temporary-password fields, policy/24-hour-expiry guidance and current administrator password proof. Do not display the submitted secret on success.

User rows open account details; edit, reset and enable/disable are routed forms. Disabling warns that sessions end while records remain. The last active administrator cannot be disabled; backend checks remain authoritative. No clinical lookup, image access, impersonation or role promotion is added.

## Genel Bakış

Show actual persisted active-patient, today-appointment, pending-review and current-month-completion counts, with useful scope labels. Upcoming appointments and reviews are clickable surfaces; linked procedures have an indigo indicator. Show nearby effective reminders and quick add actions. An empty workspace has zeros and meaningful actions. Request failure is an error with retry, never invented zero counts. There is no quota progress area.

## Patients and warnings

The list supports Turkish-normalized name-prefix search, treatment/status/archive/warning filters and full-result active-warning sorting. Preserve filters on returning from a profile. Profile tabs contain treatment information, warning history, appointments, procedures/tooth history, images and event history. Editing, archiving/restoring and issuing warnings have dedicated routes.

Seven fixed warning codes retain approved Turkish labels; other allows optional custom reason. Details display category/note/time/state; withdrawal preserves the original record and optional reason. Archived patients retain readable/withdrawable history; new warnings require an active patient. Warnings remain manual, do not send messages, and do not change appointment/procedure/review status.

## Calendar and appointment detail

First visit defaults to **Ay** at every width. **Gün / Hafta / Ay** keeps the selected Istanbul date. Monday-first weekdays are Pzt, Sal, Çar, Per, Cum, Cmt, Paz. The month name is Turkish. Today has a filled turquoise date marker; selected day has a distinct light treatment; adjacent-month dates are muted. Previous/next move one shown period; **Bugün** returns to today.

Desktop uses compact turquoise event cards with time, patient, status and warnings. Display at most two month events per day; **+N randevu** opens the daily agenda. Narrow layouts use compact dots/counts and a detailed selected-day agenda. Empty cells select the day and expose create/agenda actions. An event opens that individual appointment, not a generic list.

Appointment detail shows patient, purpose, date/time/duration, notes, independent status controls and reminder summary. **Düzenle** changes content/schedule; **Yeniden planla** reopens a terminal appointment using the existing future-time/overlap checks. Status failures stay visible. Completing an appointment never completes linked work.

**Randevunun işlemleri** lists every associated procedure name, scope/selected teeth, status and pending review indicator, with navigation to its detail. Wide event cards show a name and additional count; agenda cards show the total. Indigo differentiates associations from turquoise appointment styling. Multiple procedures remain one appointment event. Editing/reassigning through the procedure form updates appointment projections on return; no duplicate stored procedure fields are introduced.

### Reminder selection

The **Hatırlatmaları aç** master switch enables **1 saat önce**, **1 gün önce**, **Aynı gün**, and **Diğer / Özel**. Turning it off disables the entire option group at 50% opacity while retaining draft selections and times for re-enabling. Saving with the master off persists no reminders and skips validation of inactive reminder times; reopening that appointment shows the master off. Same-day uses the appointment’s Istanbul calendar date; suggest 08:00, or 30 minutes before an early start, bounded by midnight. Users can adjust the time. Custom selection displays a date-time input supporting that date or earlier dates.

Validate strictly before start; equality and later times are rejected by UI and API. A 00:00 appointment has no earlier same-day time, so explain using previous-day/custom instead. Changes survive reload. Existing read/dismissal and threshold deduplication semantics are retained; no background notification claim is made.

## Procedures, odontogram and reviews

Create procedures only from appointment detail, using its fixed patient and date context; saving returns to that visit. There is no editable planned-date field or independent new-procedure button in the history list/profile. Direct creation URLs without an appointment redirect to the calendar. Multiple work cards expose edit/note and completion actions. Editing may reassign to an eligible same-patient appointment; linked records cannot detach. Planned/in-progress dates track rescheduling. Completed/cancelled date snapshots and actual completion history remain intact. Legacy unlinked records show a clear notice and can be edited or explicitly linked without fabricating a visit. Cancelled/no-show visits explain why new/completed work is unavailable. The list/review entries remain clickable with isolated nested actions.

The original permanent-dentition chart contains exactly FDI 11–18, 21–28, 31–38, 41–48. Display upper row 18→11 / 21→28 and lower row 48→41 / 31→38. Whole-mouth requires no selected teeth; tooth scope requires a valid selection. Single mode replaces; multiple toggles; switching modes must resolve selection explicitly. Removable chips and clear controls preserve accessible feedback. No diagnosis or image interpretation is inferred.

Native tooth buttons expose number, aria-label, aria-pressed and decorative SVG. Roving tabindex provides one chart stop; arrows move by visual row/column, Home/End reach row edges, Enter/Space toggle, Tab exits. Mobile chart scrolling is contained, focused teeth remain reachable and chips wrap. Patient-profile tooth filtering reads history without modifying procedure selection.

The shared iOS-style switch label is exactly **Hocaya gösterilecek**. The native checkbox has switch semantics, accessible name, checked/disabled state and keyboard operation. Enabling creates a pending cycle; disabling withdraws; **Gösterildi** opens a routed optional-note form and resolves the current cycle. Re-flagging creates a fresh cycle while history remains. It stays available on completed work. Copy identifies this as the orthodontist’s own record, not independent supervisor approval.

## Reminders, settings and attachments

Reminders show effective unread/all/dismissed entries with read/unread/dismiss actions and source navigation. Opening/refreshing recomputes eligibility; no SMS/email/push delivery is added. A refresh must not repeatedly announce unchanged items. Default reminder booleans use shared switches. Category add/edit uses routes; archive/restore retains stable IDs.

Patient images have category filters, upload, preview and removal pages. Upload uses a native picker, JPEG/PNG and exact 5,000,000-byte limit, category and optional same-patient procedure. Actual upload/processing progress, actionable failure and private authorized images are preserved. No intrusive synthetic acknowledgement is shown in the normal upload form, while synthetic-only usage remains required by academic procedures. Local image processing is not presented as deployed Lambda.

## Verification contract

Inspect actual rendered screens at **320×568, 360×800, 390×844, 430×932, 768×1024, 1366×768 and 1920×1080**. Cover calendar, dashboard, patient list/profile, procedure switch/detail, appointment detail, mobile navigation/forms and administrator list/forms. Assert no accidental document overflow and no application dialogs. Exercise keyboard, nested actions, history, direct role/owner guards, independent statuses, associations and persistence.

Store actual screenshots in `.cache/phase2.5/screenshots/`; full-page captures retain fixed navigation at the browser viewport boundary, so inspect viewport captures and scrolled actions as well. Headless Chromium evidence does not certify physical Safari/iPhone back gestures, Android gestures, soft keyboard behavior, assistive technology or actual browser zoom. Record remaining owner acceptance checks explicitly in the Phase 2.5 report.
