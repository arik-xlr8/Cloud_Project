# Existing Azure state bootstrap

Provisioned in Phase 3B and unchanged in Phase 3C: private state storage with Entra authentication, shared keys disabled, existing Deny/IP firewall, versioning/soft deletion and scoped roles. Keep both tfstate/bootstrap and appstate/application keys intact.

Future plan/deploy identities are application-state readers; the separate reviewed infrastructure identity receives the application-state writer/lease role. Runtime identities receive no state access. No grant, firewall change, identity addition or migration was performed now.

Use scripts/validate-terraform.py for isolated schemas/mock tests. No apply/destroy is authorized. [State runbook](../../../docs/TERRAFORM_BOOTSTRAP_GUIDE.md), [current CI design](../../../docs/CI_CD_PLAN.md).
