## Current Phase 4A status

The root is initialized against the existing private `application/aws.tfstate` key and 27 reviewed application objects are provisioned. Both .NET artifacts are deployed; final drift is zero. HMAC/user initialization and actual UI/image/Entra workflows are deferred. [public verification summary](../../README.md#verification-and-evidence). Earlier Phase 3C implementation descriptions below are historical context.

# AWS application root

Phase 3C pending implementation in eu-north-1: managed dotnet10 API and image Lambdas, HTTP API, strongly indexed DynamoDB table, private/versioned S3, incoming-only notification, Secrets Manager metadata, SSM key-prefix IAM and least-privilege roles. Actual AWS application backend remains uninitialized.

Build local ZIPs with `scripts/package-lambda.py` before isolated schema/mock validation. No secret-value or password resource is present. The guarded operator tool initializes values only after separate approval.

ACM is staged: enable_certificate requests metadata; activate_custom_domain requires validated DNS and maps the regional domain. Both default false. Exact future DNS values come from certificate_dns_records/api_dns_record outputs. No DNS record is invented or changed by this root.

Use existing remote-state storage without replacing bootstrap keys. Future CI needs the bootstrap runtime permissions boundary and exact existing API ID. No provisioning/apply/deploy is authorized now. [Architecture](../../docs/ARCHITECTURE.md), [authentication](../../docs/SERVERLESS_AUTHENTICATION.md), [deployment](../../docs/CLOUD_DEPLOYMENT_PLAN.md).
