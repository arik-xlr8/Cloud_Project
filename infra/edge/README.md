# Optional Cloudflare static edge

Locally validated Terraform 5.30.0 provider resources define only the Tooth Fairy static Worker/custom hostname. No Cloudflare account access or provisioning is established. Provider-assigned Azure/AWS HTTPS works without this root.

Future activation requires separate approval, verified Workers Free, access to the existing zone and an expiring scoped operator API token. Native Azure/AWS GitHub OIDC remains mandatory; no persistent Cloudflare token is put into Actions. Use a separate key in the existing private Azure appstate container, never either bootstrap state.

The Worker verifies the exact frontend hostname, fetches the exact Azure HTTPS origin, strips credentials/query strings and never handles the API. Root/email/nameservers are outside scope. [Exact staged DNS instructions and limits](../../docs/STATIC_FRONTEND_DEPLOYMENT.md).
