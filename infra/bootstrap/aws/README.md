# Existing AWS state bootstrap

Provisioned in Phase 3B and preserved through Phase 3C: private versioned SSE-S3 state, TLS/public-access controls and native lockfile design. No existing state resource/address is removed or replaced.

Phase 3C adds disabled conditional plan/apply/deploy OIDC roles, a runtime permissions boundary and bounded maintenance policies. enable_github_federation remains false. Future application_api_id must be the exact allocated API before enabling apply-role maintenance. No secret-value write/read permission is granted directly to CI; runtime reads are separate. Privileged bootstrap/federation/boundary changes require a new owner-reviewed plan.

Validate through scripts/validate-terraform.py in an isolated copy. Never reinitialize/migrate the existing bootstrap backend as a routine check. [Runbook](../../../docs/TERRAFORM_BOOTSTRAP_GUIDE.md), [CI/CD](../../../docs/CI_CD_PLAN.md).
