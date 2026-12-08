# Serverless authentication

Both local passwords and Microsoft Entra ID are implemented. Phase 4A verified actual API/SPA registrations/scopes/redirects and API creation of one scoped Standard SecureString. Real Microsoft login, HMAC secret reads, replacement-instance key recovery and real Safari remain unverified. The two transports are explicit deployment choices, not a fallback to weaker authentication after an error.

## Persistence and authorization

DynamoDB stores current users, password hashes, security versions, session-handle hashes, explicit external identity links, refresh families, rate buckets and security audit. Every protected request reads authoritative account/session state and checks role, activation, expiry, revocation, mandatory password change and security version. No positive authorization cache survives those checks. The fixed identity directory is serialized through the same fenced transaction mechanism as clinical mutations.

Passwords use ASP.NET Identity's maintained password hasher. Production refuses `DemoCredential`; the guarded operator initializes an empty cloud directory with a strong password supplied through masked input. Passwords and signing values never enter Terraform, arguments, logs or public configuration.

Local password login retains durable 10/minute and 100/hour source limits, five-failure account lockout for 15 minutes, generic errors and dummy verification for unknown users. API Gateway additionally limits the whole demo API to 2 requests/second with burst 5. Lambda integration takes network identity from the gateway event, not a caller-controlled forwarded header.

Password change/reset, account activation transitions and proof-lockout update the security version and Microsoft token cutoff. Old sessions and renewal grants fail after those changes. An Entra token issued before/equal to the cutoff cannot establish a new session after reactivation. A fresh Microsoft sign-in is required. Account reset cannot be bypassed by Microsoft login while local password replacement is mandatory.

## Same-site custom-domain cookies

With both HTTPS hosts under `project-domain.site`, the frontend and API are cross-origin but same-site. The session cookie remains host-only `__Host-ToothFairySession`, Secure, HttpOnly, Path=/, SameSite=Lax, with seven-day absolute/idle lifetime. No Domain attribute is used. JavaScript supplies credentials only to the configured API.

Cookie mutations, including login/session creation/logout/linking, require the ASP.NET antiforgery token and an exact allowed Origin. The antiforgery cookie is Secure/HttpOnly/host-only/SameSite=Strict. CORS uses exact HTTPS origins, explicit methods/headers and credentials; never a wildcard credentialed origin. Cookie-capable origins are a separately configured subset.

Persistent Data Protection keys live in Standard SSM SecureString parameters beneath the project prefix, using AWS-managed `alias/aws/ssm`. The maintained AWS provider is configured StandardOnly and a stable application discriminator. IAM permits only that prefix; KMS operations require the SSM service and matching parameter encryption context. The image Lambda has no key-ring access. Keys are never kept exclusively in Lambda memory or /tmp, never placed in the state bucket, and never deleted automatically. A test protects a value, replaces the service provider and decrypts it through a shared fake SSM service, asserting encrypted Standard parameters. Phase 4A observed the actual API role create one Standard SecureString with alias/aws/ssm; operator reads were metadata-only. Replacement-instance protect/decrypt verification remains pending.

## Provider-assigned HTTPS fallback

Azure Blob and execute-api hosts are cross-site. They use `X-Session-Transport: bearer` and no cookies. A random 256-bit opaque access token expires in five minutes; a separate random renewal handle is hashed in DynamoDB and rotates once atomically. Replay revokes the entire family, including a newly rotated access token. Absolute lifetime remains seven days from original login and is never extended by refresh.

The Angular service holds access/renewal tokens only in memory and serializes concurrent refreshes. No localStorage, sessionStorage, IndexedDB, URL token or service-worker cache is used. Refresh/tab close requires a new login; this is the explicit usability cost of avoiding persistent browser credentials and third-party cookies. Same-site password-cookie deployments retain reload continuity. Entra still needs its valid JWT; after a full reload loses the MSAL memory cache, interactive Microsoft sign-in can be required even when the bound cookie remains.

Bearer mutations still require an exact approved Origin, JSON/custom headers and an explicit credential. They do not use ambient browser authentication, so cookie antiforgery is not used for this transport. A malformed credential never falls back to another authenticated method.

## Microsoft Entra

Separate single-tenant API/SPA registrations expose only delegated `access_as_user`. MSAL Browser 5.31 uses PKCE popup flow, in-memory cache and a dedicated `/auth-bridge.html` with the supported redirect-bridge module. It does not use an Angular callback route or hash routing. Silent renewal uses only access/refresh-token grants; it does not attempt a hidden iframe or depend on third-party Microsoft cookies. Interaction-required errors lead to explicit sign-in.

The backend validates RS256 signature, configured tenant v2 issuer, API audience, expiry/not-before, tenant, GUID object ID, token version, issued-at and delegated scope. Signing-key discovery is HTTPS-only with key-rotation refresh. Graph/SPA tokens, ID tokens without the delegated scope, wrong tenants/audiences and expired/invalid signatures fail.

A valid Microsoft token alone grants no account. Linking requires a full local session, password proof within five minutes and explicit Microsoft selection. The persistent (tid, oid) hash maps to the existing internal user ID; never email or display-name matching. Every Entra request requires both a valid Microsoft API token and its bound app session. Cookie mode sends the session cookie; bearer mode sends `X-App-Session` alongside the Entra Authorization header. Renewal revalidates the same identity. Unlink/relink recovery remains an audited operator procedure outside the UI.

## Limits and future verification

Logout revokes the application session/family and clears client memory; it does not globally revoke Microsoft SSO. Already-authorized in-flight requests can finish and issued image links remain usable for up to 60 seconds. Administrator reset power necessarily lets a recovery operator know a temporary password; the Administrator role itself has no clinical API privileges.

The 7-day local behavior, cross-instance revocation, rotating renewal, explicit linking, real RSA claim validation, CORS/CSRF/roles and encrypted key persistence have local test coverage. Cloud gates: actual Entra tenant permission/consent and popup on iPhone Safari, cold-start/replacement with real SSM, runtime IAM denials, real distributed rate limits, HTTPS cookies and exact CORS preflight.

References: [MSAL caching](https://learn.microsoft.com/en-us/entra/msal/javascript/browser/caching), [redirect bridge](https://learn.microsoft.com/en-us/entra/msal/javascript/browser/redirect-bridge), [claims validation](https://learn.microsoft.com/en-us/entra/identity-platform/claims-validation), [AWS SSM Data Protection](https://github.com/aws/aws-ssm-data-protection-provider-for-aspnet).
