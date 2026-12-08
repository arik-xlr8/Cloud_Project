# Authentication implementation

Phase 3C extends the existing local authentication to persistent serverless operation. [SERVERLESS_AUTHENTICATION.md](SERVERLESS_AUTHENTICATION.md) is the current detailed contract for Entra, cookies, memory bearer, renewal, revocation, SSM key storage, CSRF and cloud verification gates.

Local development keeps SQLite, the original secure seven-day session cookie, local key files and loopback HTTPS. Account initialization remains masked and refuses to overwrite existing credentials. Account names/display names belong to local data; no real owner's records or passwords were moved to cloud. Local demo flags are not accepted in production.

Both transports enforce Orthodontist/Administrator separation, current active state and version, mandatory password changes, owner-scoped records, ETags, idempotency and recent password proof for sensitive actions. Local password login retains durable source/account lockout. Reset/deactivation invalidates sessions across instances; Entra adds a token issued-at cutoff and explicit (tid,oid) linking.

No clinical feature, warning/history behavior, reminder flow or approved UI was removed. Tests use synthetic records and generated passwords. Current execution counts and limitations are in [public verification summary](../README.md#verification-and-evidence); earlier phase reports retain historical local evidence.
