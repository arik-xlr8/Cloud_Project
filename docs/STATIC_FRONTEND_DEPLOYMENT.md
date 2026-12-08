# Azure static frontend and DNS

Phase 4A created dedicated North Europe StorageV2 Hot LRS `tfweb720a0b85`, with origin `https://tfweb720a0b85.z16.web.core.windows.net`. **Phase 4B published Angular/index/runtime/bridge through Entra OAuth on December 8, 2026.** All 26 public files match the reviewed manifest; 45 live checks passed, including desktop/mobile rendering, deep-link guards, API connectivity and exact-origin CORS. No custom hostname/certificate/Worker exists. Private Terraform state remains separate and unchanged. [Current evidence](PHASE_4B_VERIFICATION.md).

## Keyless configuration and publishing

The account uses pinned AzAPI 2.14 ARM GET/PUT, exporting only `properties.primaryEndpoints.web`. AzureRM account Read was rejected because it lists keys even when Shared Key is disabled. Static website configuration still uses AzureRM 5.16 with `storage_use_azuread=true`; shared access keys remain disabled, default OAuth is enabled and HTTPS/TLS 1.2 are required. The actual provider implementation of `azurerm_storage_account_static_website` uses an Azure-AD-capable storage data-plane client for Set/Get Blob Service Properties. Static website configuration requires `Microsoft.Storage/storageAccounts/blobServices/write`; public asset uploads instead require the appropriate Blob data role.

The current REST ARM schema also documents `properties.staticWebsite` for Blob Services in API 2026-04-01. An AzAPI resource is therefore a possible reviewed alternative if a real provider defect appears; it is unnecessary for the selected supported AzureRM path. Never enable shared keys as a workaround. The selected OAuth static-website configuration and an actual operator `--auth-mode login` blob upload succeeded in Phase 4A. New application state was inspected without secret values.

Future GitHub OIDC uses `azure/login`. Only the publishing identity gets Storage Blob Data Contributor scoped to the dedicated `$web` container. `scripts/deploy-static.py` uses explicit `az storage blob upload-batch --auth-mode login`, followed by runtime config and index uploads last. It never calls listKeys, uses SAS or creates a permanent deployment token. The authorized initial operator now has Storage Blob Data Contributor scoped only to `$web`; the real infrastructure operation is complete. Future CI rights remain disabled.

The current public deployment contains 26 compiled Angular HTML/JS/CSS/icons/bridge/runtime files (897,809 bytes), including only public API/Entra identifiers. The historical `phase4a-verification.txt` is preserved. Artifact secret scanning found zero issues; no SQLite file, attachments, state, password, secret or source map is published. Index/runtime configuration use no-store and other current assets use no-cache. No blob was deleted. Retention of old assets has a small growing storage cost and requires a separately reviewed cleanup policy.

Production Angular CSS critical inlining is disabled. Otherwise the build inserts an inline style-loader script that the deployment's `script-src 'self'` policy correctly blocks. Minification remains enabled, styles load as an external stylesheet, and no UI styling or business behavior was changed. Live Chromium checks verify the published CSP does not block the application on desktop or a mobile viewport. Mobile viewport emulation is not physical iPhone Safari verification.

## Routes and authentication bridge

Path routing is retained. Index and 404 document are both `index.html`; direct deep links therefore render Angular even when the Blob endpoint returns HTTP 404. This status is an accepted limitation of provider hosting, not a broken route. The optional Worker rewrites extensionless application routes to /index.html with 200; missing JS/CSS stays an error rather than receiving HTML.

The dedicated `auth-bridge.html` and compiled bridge script are real public assets, independent of Angular routing/guards. Exact HTTPS bridge URIs are registered in Entra. No hash-router migration was made. Compiled-asset tests cover deep-link/refresh guards and bridge assets, while existing mobile tests cover browser back, calendar restoration and linked patient routes. They do not constitute a live Microsoft popup or real iPhone test.

The deployment adds a restrictive CSP meta tag and public runtime configuration; Azure Blob cannot supply arbitrary response security headers. The optional Worker supplies no-referrer, nosniff and framing protection plus a popup-compatible opener policy. API security headers are separate. No clinical response is hosted or cached by the public frontend.

## DNS and HTTPS decision

Read-only DNS identifies Cloudflare authoritative nameservers `keaton.ns.cloudflare.com` and `penny.ns.cloudflare.com`. The owner confirmed the domain is correct and currently has Hostinger access only. Hostinger zone edits are ineffective while those nameservers remain authoritative. No nameserver migration, record, SSL mode, root website or email change is authorized.

A plain CNAME from the frontend to Azure Blob does not provide a valid custom-domain HTTPS certificate. Optional `infra/edge` defines a static-only Cloudflare Worker plus a custom domain for `toothfairy.project-domain.site`. It fetches the exact provider-assigned Azure HTTPS hostname with normal certificate verification, strips cookies/authorization/query strings, and never proxies the API. Angular assets still originate in Azure and call AWS: the third provider is only an optional HTTPS edge.

Workers Free currently allows 100,000 requests/day and 10 ms CPU per invocation. No paid plan, Azure CDN or Front Door is selected. Actual account Free eligibility and hostname/certificate activation remain unverified. Cloudflare's ordinary Universal SSL covers the root and first-level hosts in a full DNS setup; do not assume it covers `api.toothfairy.project-domain.site`.

The API uses a regional API Gateway domain with an exact ACM certificate in eu-north-1, and a DNS-only CNAME. The browser connects directly to AWS TLS, so the nested API hostname does not depend on Cloudflare Universal SSL. The approved first-level alternative is also supported. ACM integrated non-exportable public certificates and API custom-domain mapping add no separate certificate/domain fee; HTTP API usage remains billable.

## Exact remaining owner actions, only after new approval

1. Obtain/recover authorized access to the existing Cloudflare zone. Hostinger alone cannot perform the required authoritative changes. Keep existing nameservers and all unrelated/root/MX/TXT records.
2. Reuse the provisioned frontend/API and completed Phase 4B provider-URL publication with bearer transport. Administrator/HMAC initialization is already complete and must not be repeated. This route needs no custom DNS or Cloudflare access.
3. If custom domains are then approved, set AWS `enable_certificate=true`, keep `activate_custom_domain=false`, and read the resulting `certificate_dns_records` output.
4. In Cloudflare, add each output record exactly: type CNAME, full output name, full output value, TTL **300 seconds**, proxy **off / DNS only**. Keep validation records for renewal.
5. After ACM is issued, enable `activate_custom_domain=true`. Add `api_dns_record`: CNAME, name `api.toothfairy` (or approved `api-toothfairy`), value equal to the output regional target `d-….execute-api.eu-north-1.amazonaws.com`, TTL **300 seconds**, DNS only. Do not CNAME to an invented API ID or the frontend.
6. Activate the optional Worker/custom-domain Terraform root with the actual Azure origin. The Workers Custom Domain resource creates/manages its dedicated hostname DNS/certificate; no manual frontend CNAME to Blob is needed. Its DNS TTL is Cloudflare-managed. Do not overwrite an existing record without checking ownership first.
7. Add the exact custom frontend origin to Azure redirect URIs, API/S3 CORS and cookie-origin configuration; redeploy public runtime config in cookie mode after HTTPS verifies.

The output-dependent CNAME names/values do not exist before allocation. Reporting literal values now would fabricate DNS instructions. Once allocated, `terraform output -json certificate_dns_records` and `terraform output -json api_dns_record` provide the exact values for the owner; identifiers are not secrets but outputs still stay private by default.

Cloudflare Terraform uses a short-lived, account/zone-scoped API token with expiry, supplied only to a future local operator environment. Cloudflare native GitHub OIDC is not part of this design. This is a documented optional third-provider exception; the required Azure/AWS deployments use OIDC. No token was created/requested and no persistent deployment token is stored in Actions.

References: [Blob static websites](https://learn.microsoft.com/en-us/azure/storage/blobs/storage-blob-static-website), [Set Blob Service Properties](https://learn.microsoft.com/en-us/rest/api/storageservices/set-blob-service-properties?tabs=microsoft-entra-id), [ARM Blob Services 2026-04-01](https://learn.microsoft.com/en-us/rest/api/storagerp/blob-services/set-service-properties?view=rest-storagerp-2026-04-01), [custom-domain limitations](https://learn.microsoft.com/en-us/azure/storage/blobs/storage-custom-domain-name), [Workers pricing](https://developers.cloudflare.com/workers/platform/pricing/), [Universal SSL coverage](https://developers.cloudflare.com/ssl/edge-certificates/universal-ssl/limitations/), [expiring scoped Cloudflare tokens](https://developers.cloudflare.com/fundamentals/api/how-to/create-via-api/).
