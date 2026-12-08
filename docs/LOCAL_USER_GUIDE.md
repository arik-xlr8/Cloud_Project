# Tooth Fairy local user guide

The usable Phase 2.5 application runs locally over HTTPS. Its interface is Turkish. Use only synthetic clinical records. This is an academic prototype, not a production healthcare system.

## Start and stop on Windows

Run from the repository root in PowerShell:

```powershell
# First machine setup only; portable tools remain inside this project.
./scripts/Install-LocalTools.ps1
. ./scripts/Use-LocalTools.ps1
./scripts/Install-Dependencies.ps1

# First empty installation only; passwords are entered with masked input.
./scripts/Initialize-LocalAccounts.ps1

# Start both servers in hidden background processes.
./scripts/Start-Local.ps1
```

Open **https://localhost:4200**. A project-local self-signed certificate is generated automatically; the system trust store is not modified. On the first visit, accept the certificate exception **only for this localhost application**. HTTPS is required for login; the HTTP endpoint on 5080 serves the original health diagnostic, not an insecure login alternative. If the browser refuses the localhost certificate exception, use another local browser profile; do not disable certificate checks globally.

If the browser reports a connection error, open **https://127.0.0.1:4200/login** in a browser on the computer running the project. The frontend binds to IPv4 loopback explicitly so IPv4 clients can reach it. Keep the `https://` prefix: plain HTTP on port 4200 cannot serve this application. Both addresses are covered by the local certificate; a first-visit certificate exception may be needed for each address. A browser on another device cannot use these loopback addresses to reach this computer.

After successful sign-in, the application loads a fresh document on the same address so an older login tab cannot request page files removed by a local rebuild. If a tab opened before this fix displays **Failed to fetch dynamically imported module**, press **Ctrl+F5** once or reopen `/login` on the same address. Keep the same hostname to retain its session cookie.

The initial usernames are `<owner-clinician>` (Orthodontist) and `<owner-admin>` (Administrator). Their supplied temporary local credentials have already been initialized on the owner's workspace. They are intentionally absent from these instructions. Re-running initialization preserves existing users and passwords. Change temporary credentials through **Ayarlar → Şifreyi değiştir**. No Microsoft login is available until real Entra configuration is implemented.

For local operator maintenance, `ToothFairy.Local set-display-name` accepts redirected JSON containing `username` and `displayName` in Development. It updates only the account display name, records an audit entry and preserves credentials, roles, sessions and clinical records. Personal display names remain in local data, never in source or demo fixtures.

```powershell
./scripts/Stop-Local.ps1
```

The stop script terminates only the recorded launcher processes and their children after checking their script paths and creation times. Separate foreground terminals remain available through `Start-Backend.ps1` and `Start-Frontend.ps1`, stopped with Ctrl+C. Ports 4200, 5443 and 5080 must be free. Logs are in ignored `.cache/Backend.log`, `.cache/Frontend.log` and their `-error.log` companions. If startup reports a busy port, stop the existing project servers before retrying.

Login remains valid for seven days from sign-in, including periods of inactivity and normal browser restarts while the cookie is retained. Activity does not extend that deadline. After installing the seven-day session update, sign out and back in once to replace an existing shorter session. Signing out, changing/resetting the password or deactivating the account still revokes access immediately.

## Optional demonstration records

```powershell
./scripts/Initialize-DemoData.ps1
```

Enter the target orthodontist username at the prompt. This explicitly seeds an empty workspace: six `Demo Hasta` records, warnings with 0/1/2/3/6/8 active counts, upcoming and historical appointments, procedures, pending reviews, reminders and generated tooth illustrations. There are no real patient names, contacts or photographs. Existing clinical work prevents seeding; re-running a completed seed makes no duplicate records. New user accounts always start empty.

```powershell
./scripts/Reset-DemoData.ps1
```

Choose the same username and type `RESET DEMO`. Reset uses the recorded demo IDs, preserves accounts/passwords/settings/categories, and refuses if additional clinical records were created after the seed. It removes the demo's own records, including edits to those demo records; it is not a general-purpose data wipe or undo. Back up valuable work first. Never delete the entire `.local` directory as a routine reset.

## Everyday workflow

1. **Genel Bakış** displays your actual stored counts, upcoming appointments, pending reviews and reminders. Quick actions open patient and appointment forms. An empty workspace shows zero counts and actionable empty states.
2. **Hastalar → Hasta ekle** creates a synthetic patient. Search uses the beginning of the name/reference with Turkish case normalization. Combine treatment/status/archive/warning filters; active-warning sorting covers the full result set before pagination. Clicking the whole row (or focusing it and pressing Enter) provides overview, warnings, appointments, procedures/tooth history, images and event history.
3. **Uyarı Ver** records one manually selected warning. Red circles beside names show up to five, followed by `+N`; focus/hover announces the exact count. **Uyarıyı Geri Çek** preserves the category, note, time and optional withdrawal reason. Warnings never send messages or automatically restrict treatment. Archiving a patient retains history and blocks new child records; restore to resume additions.
4. **Randevular** provides day/week/month views, duration, status, patient, notes and reminder intervals. Times use Istanbul. Only planned appointments reserve time; adjacent intervals are allowed and overlaps are rejected. Future time is required for creation/rescheduling. Completion requires the appointment to have started; **Gelmedi** requires its end. Appointment completion does not complete procedures.
5. Open **Randevular → a visit → İşlem ekle**. The patient and date come from that visit; choose the category, notes and whole-mouth/teeth scope. Saving returns to the visit, which can contain several procedures. Use each card’s **Düzenle / not ekle** or **Tamamla** actions. Actual completion time is recorded separately. The **İşlemler** page is the combined history/filter/review list; it directs new work to appointments. Patient profile tooth selection filters historical procedures without altering them.
6. **Hocaya gösterilecek** creates a pending review request. Turning it off withdraws that request. **Hoca Kontrolü → Gösterildi** records your own statement and optional note; this is not independently verified supervisor approval. Re-flagging starts a fresh cycle while retaining history.
7. Quota tracking has been removed by the owner. Existing legacy records remain stored but are not exposed or modified.
8. **Hatırlatıcılar** and the header bell show unread counts, read/unread/dismiss controls and record navigation. Reminders are recalculated on opening/refreshing, not sent in the background. Dismissed/read state survives restart. Appointment time/revision changes and a genuinely new threshold may produce a new reminder.
9. **Görseller → Görsel ekle** accepts synthetic JPEG/PNG up to 5,000,000 bytes. Pick before/after/X-ray/other and optionally a related procedure. Upload progress and processing state are real local results. Thumbnails/originals require your session; removal blocks new reads. Limits: 20 retained images per patient, 100 per workspace, 50 upload reservations per Istanbul day. Corrupt, animated and oversized-dimension images are rejected.
10. **Ayarlar** manages treatment/procedure categories, default reminder intervals and your password. Default changes affect new appointment forms. Existing records retain category IDs after renaming or archiving.

## Phase 2.5 calendar and mobile workflow

The calendar opens in **Ay**. Choose **Gün / Hafta / Ay** without losing the selected date. **Bugün** returns to today, arrows move the shown period, and an empty cell selects its day. On desktop, click a whole appointment card; **+N randevu** opens that day’s agenda. Mobile shows compact dots/counts plus a readable agenda below. Patient names in calendar cards and agendas are plain text: clicking them opens the appointment details with the rest of the card. Warning indicators keep their separate link to patient warnings; the appointment detail still links to the patient profile.

Appointment reminders offer **Hatırlatma yok**, **1 saat önce**, **1 gün önce**, **Aynı gün** and **Diğer / Özel**. Same-day uses the appointment’s Istanbul date and suggests 08:00; early appointments suggest 30 minutes earlier. Adjust this time or enter a custom date/time on the same or an earlier day. It must be strictly before start. A midnight appointment needs an earlier-day reminder. Clearing reminders removes all options. Read/dismissal states persist; refreshing does not resend duplicates. No email, SMS or background delivery is added.

**Randevunun işlemleri** lists associated procedures, selected teeth, status and review state. Editing can move work to another eligible same-patient appointment; it cannot remove the relationship. When an appointment moves, planned/in-progress procedure dates follow it. Completed/cancelled historical dates and actual completion times stay unchanged. Completing or cancelling a visit never automatically completes procedures. Cancelled/no-show visits must be replanned before adding or completing work. Existing unlinked records remain available, show an old-record notice and can be linked explicitly. **Yeniden planla** preserves links and reminder configuration.

Mobile bottom destinations are Genel Bakış, Randevular, Hastalar, İşlemler and Daha Fazla. The last screen exposes Hoca Kontrolü, Hatırlatıcılar, Ayarlar and Çıkış Yap. Forms, details, warnings, reviews and images open their own pages. Use visible **Geri / Vazgeç** or browser back/forward; navigation, refreshing and closing do not prompt about unsaved edits. Use **Kaydet** to persist changes. Saved forms do not accumulate extra edit entries. Search/filter and calendar state persist in the URL; scrolling is restored within the current application session. Opening a detail link directly provides a parent-page fallback.

Under **Ayarlar → Görünüm**, toggle **Koyu tema** to change appearance immediately. This preference is stored in the current browser and also applies to the login screen. Turning it off restores the white theme; aquatic accents and clinical images retain their original colors. The administrator settings screen has the same appearance control.

## Administrator workflow

The administrator sees account-only totals and **Kullanıcı Yönetimi**. Search/filter users, create an orthodontist, edit account names, reset a password or enable/disable access. Administrative changes ask for the administrator's current password. New/reset passwords must have 12–128 characters, uppercase/lowercase/digit/symbol and exclude the username. Temporary replacement credentials expire in 24 hours and force a change before clinical access. The last active administrator cannot be disabled. Disabled users' records remain stored, but their previous sessions stay invalid even after reactivation. Administrators have no clinical views, image access or impersonation.

## Persistence and troubleshooting

SQLite, private attachments, session records and Data Protection keys are in ignored `.local/`. Stop both servers before making a coherent backup of this whole directory; retain the key ring with the database. Do not publish or commit backups. SQLite is durable but not encrypted at rest; protect the Windows account and disk. The local TLS certificate expires after three months; regenerate only the TLS files after verifying the exact `.local/tls` path and stopping the servers, then run `Initialize-LocalHttps.ps1`.

Stale record messages mean another update won: reload before editing again. A changed-page warning requires restarting from the first page. Five failed password attempts lock the account for 15 minutes. The sole administrator has no unauthenticated recovery endpoint; wait for lockout expiry, or separately authorize an audited operator recovery if the password is lost. Initialization never resets it.

## Verification

Stop manually running servers before tests; tests use isolated temporary databases, generated credentials and synthetic images, never the owner's passwords or database.

```powershell
./scripts/Stop-Local.ps1
./scripts/Validate.ps1
# Optional individual suites:
. ./scripts/Use-LocalTools.ps1
dotnet test backend/CloudProject.slnx -c Release
npm.cmd --prefix frontend test
npm.cmd --prefix frontend run test:e2e
```

See [public verification summary](../README.md#verification-and-evidence), [security implementation](AUTHENTICATION_SECURITY.md) and [acceptance matrix](ACCEPTANCE_CRITERIA.md). This guide describes the local product. Subsequent [public verification summary](../README.md#verification-and-evidence) and [public verification summary](../README.md#verification-and-evidence) reports record real cloud workflows: sign-in, DynamoDB, private S3, Lambda, remote state, GA4 and OIDC delivery. Cosmos is retired.
