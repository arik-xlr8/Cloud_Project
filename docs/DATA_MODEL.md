# Tooth Fairy data model

Current Phase 3C storage is [DynamoDB in cloud mode](DYNAMODB_MIGRATION.md) and SQLite in local development. The pending Cosmos design is retired after inspection confirmed that no Cosmos resources exist. No user data was migrated.

The domain types in `backend/CloudProject.Api/Domain/Models.cs` remain shared by both adapters. Documents have server IDs, timestamps and opaque ETags. Owner IDs are supplied by authenticated backend context, never client DTOs. The identity directory is internal; clinical owner partitions remain separate.

| Records | Preserved behavior |
| --- | --- |
| Patient, Category, Preferences | Owned patient lifecycle, category relationships, independent settings |
| PatientWarning | Manual issue/withdrawal; immutable history; active counts derived from records; no cap/automatic issuance |
| Appointment | UTC intervals, Istanbul display, concurrent overlap protection, revision-bound reminders |
| Procedure | Required appointment for new work; legacy nullable links retained; date follows appointment until completed/cancelled |
| ClinicalEvent, procedure Review | Persistent review cycles/shown/withdrawal and procedure history |
| ReminderState | Persistent read/dismiss/resolution state; recomputed candidates; no outbound notification |
| Attachment, UploadIntent | Processing status, HMAC authorization, exact S3 version IDs, leases and deletion tombstones |
| User | Canonical username, role, active flag, adaptive password hash, security version, Entra cutoff, reset/lockout state |
| AppSession, SessionFamily, RefreshGrant | Hashed handles, expiry, auth method, bound Microsoft identity, one-use renewal/replay revocation |
| ExternalIdentityLink | Explicit validated tenant/object identity to internal user mapping |
| SecurityAudit, RateBucket | Protected identity events and persistent account/source login controls |
| CommandReceipt, OwnerRevision | Idempotency and revision-bound pagination |
| Quota | Inactive legacy data only; no active endpoints, new tracking or reminders |

```mermaid
erDiagram
  USER ||--o{ PATIENT : owns
  PATIENT ||--o{ PATIENT_WARNING : retains
  PATIENT ||--o{ APPOINTMENT : schedules
  APPOINTMENT ||--o{ PROCEDURE : groups
  PROCEDURE ||--o{ CLINICAL_EVENT : records
  PATIENT ||--o{ ATTACHMENT : owns
  PROCEDURE o|--o{ ATTACHMENT : optionally_links
  USER ||--o{ APP_SESSION : authenticates
  USER ||--o{ EXTERNAL_IDENTITY_LINK : explicitly_links
  USER ||--o{ REMINDER_STATE : acknowledges
```

SQLite keeps its WAL/immediate transaction behavior and indexed local projections. DynamoDB uses strong primary-table materialized indexes and fenced staged publication rather than Cosmos continuations or eventual GSI reads. The actual schema, transaction limits, 220-row commit test, interrupted-write handling, pagination/performance limits and no-automatic-compaction decision are documented in [DYNAMODB_MIGRATION.md](DYNAMODB_MIGRATION.md).

Warning counts remain exact derived active counts and withdrawal records remain visible in history. No clinical history expires automatically. Images remain private; metadata never stores presigned URLs. Password reset/deactivation invalidates sessions without deleting clinical partitions. Already-authorized in-flight requests and previously issued short image URLs retain their documented limits.

No import of existing local records, credentials or sessions is authorized. A future migration requires a separate synthetic-data plan. [Authentication](SERVERLESS_AUTHENTICATION.md), [API](API_CONTRACT.md), [product rules](PRODUCT_REQUIREMENTS.md).
