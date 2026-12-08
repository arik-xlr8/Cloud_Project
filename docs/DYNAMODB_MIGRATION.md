# DynamoDB persistence and migration

Phase 3C implemented the production adapter; Phase 4A created `tf-720a0b85-records` in eu-north-1. Actual ACTIVE/PAY_PER_REQUEST/encryption/deletion-protection/100-unit caps and an empty consistent directory COUNT are verified. No local patient records were uploaded. Emulator tests remain distinct from future authenticated AWS durability/concurrency/latency/billing tests. [public verification summary](../README.md#verification-and-evidence).

## Adapter and schema

The existing domain services use `IDocumentStore` / `IStoreTransaction`. Development keeps `LocalStore` (SQLite); `Cloud:Enabled=true` selects `DynamoDocumentStore`. Production rejects the local adapter. The API and image Lambda use the same persistent adapter and domain types.

One Standard table has string keys `pk` and `sk`. The server chooses `pk=appUserId` for clinical data and the internal `directory` partition for accounts, sessions, links, rate buckets and audit. IDs cannot select another user's partition. Orthodontist and Administrator checks precede clinical access; administrators have no clinical workspace access.

| Access pattern | Primary-table access |
| --- | --- |
| Document by type and ID | Strong GetItem at `d#Type#Id` |
| Owner/type list, dashboards and reminders | Strong Query of owner and type prefix; fetch all matching pages before projection |
| Patient children and warning history | Materialized `$patient#patientId#Type#id` index rows |
| Calendar and overlap candidates | Materialized UTC `$day#date#appointmentId` index rows, including every intersected day; final exact interval check |
| Canonical username | Materialized `$username#hash` reservation in directory |
| Warning counts | Derive from active warning documents; withdrawn history remains |
| Linked procedures, reviews, reminder state | Persist the existing domain records and associations |

Indexes are primary-table rows, committed with their documents. Eventual GSIs are unnecessary and never decide uniqueness or booking conflicts. No routine operation uses DynamoDB Scan. Some owner/type screens still materialize a whole small-practice result before revision-bound pagination; this is not a scalable search engine. Directory authorization also incurs writes to extend idle time. Measure request units and latency before larger datasets.

## Concurrency and atomic publication

A conditional 15-second lease fences each partition writer before domain reads and validation. All writers, including image workers, follow this protocol. Busy leases receive bounded retries; exhausted contention returns a controlled 503. Clinical ETags still return 412 on stale edits; actual overlap returns 409.

A command may update more than DynamoDB's 100-action transaction limit. Each staged transaction contains at most 90 actions and 2 MB, includes a conditional lease/fence update and writes rows containing current/next values with a unique transaction ID. The final transaction commits a publication marker and advances/releases the partition guard. Readers use strong reads and accept staged values only for committed transaction IDs, then verify that the partition revision did not change while reading. Interrupted stages remain invisible, including after an unrelated later write. The 220-record emulator test and an injected second-batch failure exercise this distinction.

Each serialized document is limited to 160 KB so two versions plus metadata remain below the 400 KB item limit. Lease expiry fails the command instead of publishing partial effects. This deliberately trades throughput for understandable correctness in a small clinic. It is not a claim of multi-partition atomicity: a request already authorized when an account is disabled may finish.

Publication markers and tombstones currently have no automatic TTL/garbage collection. Session expiry and command-receipt validity are checked by application time; DynamoDB TTL is not an authorization mechanism. Plan a separately reviewed, snapshot-safe compaction before long-running production use. Retained history, failed stages and authentication churn affect storage/request costs.

## Local evidence

Six tests use the official DynamoDB Local 3.3.2 emulator with AWS SDK requests, in-memory tables and a loopback-only Java launcher: simultaneous booking conflict; session persistence/reset/deactivation across service replacement; username uniqueness; owner/index/warning behavior; 220-row atomic publication; interrupted staged writes. No live AWS endpoint is used.

`scripts/install-dynamodb-local.py` verifies the pinned archive checksum and compiles `DynamoLoopback.java` with Java 17+. Test fixtures create only synthetic users/records. SQLite regressions continue to exercise all existing product workflows.

## Capacity and future migration gate

Terraform selects PAY_PER_REQUEST, Standard, AWS-managed encryption, deletion protection and maximum on-demand read/write units of 100 each. PITR is disabled for the synthetic demo to avoid an unapproved recurring charge. On-demand avoids idle provisioned capacity; a provisioned Free Tier allowance must not be assumed available to this Free Plan. Transactional writes and materialized indexes amplify costs. Throttling limits are not a spending cap.

Initial cloud setup starts an empty directory through the guarded operator tool, using a new strong administrator password. Existing local demonstration credentials are refused in cloud mode. The administrator then creates orthodontist accounts; no automatic fixture population.

No bulk SQLite importer is provided or executed: transferring local records is a separate, potentially sensitive action. If later authorized for synthetic data only, stop writes, create an encrypted local backup, preserve owner/document IDs and ETags, rebuild all indexes through the adapter, exclude sessions/rate buckets/old credentials, copy private objects with exact versions, compare counts/relationships/warnings/reviews/reminders, then test isolation and restart behavior. Never copy raw SQLite files to Lambda or Terraform state.

References: [DynamoDB transactions](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/transaction-apis.html), [DynamoDB Local](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/DynamoDBLocal.DownloadingAndRunning.html), [cost model](COST_ESTIMATE.md).
