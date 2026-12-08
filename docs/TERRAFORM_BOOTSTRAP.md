# Terraform bootstrap

Both Azure and AWS bootstraps were provisioned in Phase 3B and are unchanged in Phase 3C. Existing remote-state resources, lineages and application RG are preserved. The AWS application backend has not been initialized. No bootstrap recreation, state migration, apply or destroy is authorized now.

Current instructions: [state and recovery runbook](TERRAFORM_BOOTSTRAP_GUIDE.md), [disabled OIDC design](CI_CD_PLAN.md), [next approved provisioning sequence](CLOUD_DEPLOYMENT_PLAN.md). Five roots are validated locally in isolated copies; schema/mock tests never open the real backends.

Phase 3C removes only uncreated F1/Cosmos declarations after state inspection and adds pending Blob/serverless application resources. Actual cloud creation remains a separate approval. Historical [public verification summary](../README.md#verification-and-evidence) and [public verification summary](../README.md#verification-and-evidence) are retained unchanged.
