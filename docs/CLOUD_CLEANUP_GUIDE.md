# Cloud cleanup guide — no cleanup authorized or executed

Current baseline is [Phase 4A](PHASE_4A_VERIFICATION.md), December 8, 2026. Cleanup requires separate explicit approval, including any data/version deletion and temporary removal of deletion protections. Never use an account-wide sweep, automatic destroy or an empty replacement state. F1/Cosmos/Key Vault/Workers/ACM are absent; historical cleanup lists referring to those services are obsolete.

## Actual retained footprint

| Owner/root | Current scope |
| --- | --- |
| `infra/azure` | 10 managed objects: existing RG `tf-720a0b85`, public `tfweb720a0b85`, static website, `$web` operator role, API/SPA registrations/SPs/identifier/preauthorization |
| `infra/aws` | 27 managed objects: two Lambdas/runtime roles, HTTP API, DynamoDB, private image bucket and settings/events, secret metadata, three logs |
| `infra/bootstrap/azure` | Original 6 objects; private `tfstate720a0b85`, tfstate/appstate containers, state roles, RG |
| `infra/bootstrap/aws` | Original 7 objects; private versioned `tf-state-720a0b85` and settings |
| API runtime, outside Terraform | One Standard SecureString beneath `/toothfairy/720a0b85/data-protection/`; preserve for retained encrypted authentication material |
| AWS service, outside Terraform | Automatic `AWSServiceRoleForAPIGateway`; only remove after proving no account resource still uses it and obtaining approval |
| Manual account items | Existing monthly USD 5 budgets/notifications and Azure annual USD 25 budget; preserve |

The frontend currently contains only `phase4a-verification.txt`. Application S3 and identity directory are empty; later Phase 4B data would change the destruction review. Secrets Manager has no value yet. Local `.local` DB, images, keys, TLS, credentials, unrelated roles and root/domain/email/DNS are never cloud-cleanup targets.

## Future ordered cleanup procedure

1. Verify exact account/regions/resource ownership, current states, all newly added data and delayed billing. Stop approved application writers/triggers/deployment jobs and wait for bounded retries. Collect required synthetic demonstration evidence first.
2. Privately back up **all four** authoritative remote states, outputs, lineage/serial and required data/key recovery material. State keys are Azure `bootstrap/azure.tfstate` in tfstate and `application/azure.tfstate` in appstate; S3 `bootstrap/aws.tfstate` and `application/aws.tfstate`. Never expose these backups.
3. Prepare and inspect separate application destroy plans while remote backends remain usable. Explicitly review disabling `prevent_destroy` on the RG/public account/DynamoDB and DynamoDB deletion protection. Changes to those protections are not authorized by this guide.
4. Inventory every version/delete marker/multipart upload in **only** `tf-images-720a0b85`. Approve exact data/version deletions separately before removing the bucket. Keep `force_destroy=false`; no unreviewed recursive purge. Preserve DP keys until retained material no longer needs them.
5. Remove only reviewed application resources through their valid states. Track Secrets Manager's seven-day recovery window and final deletion status; never force-delete. Retained log groups do not disappear just because their events expire. Explicitly handle runtime-created SSM parameters after exact prefix/name inventory and approval; they are not removed by Terraform.
6. Remove project Entra/CI trust only after use. Phase 5 OIDC now exists; under a separately approved cleanup remove only project-owned roles/provider grants; shared providers and unrelated identities remain. The service-linked API Gateway role is AWS-managed and account-scoped; prove it is unused before separately approving its removal.
7. Keep both state backends alive until application destruction is complete. Privately migrate bootstrap states to reviewed secure local backends while their remote storage still exists, using normal `init -migrate-state` with an inspected prompt. Verify destination content/lineage/resource addresses. No forced state push, force-copy, forced unlock or empty-state replacement.
8. Inventory all versions/delete markers/lockfile history in the **exact** state bucket and retained Azure blobs. After explicit data-deletion approval and verified recovery, delete only reviewed entries. Respect Azure version/soft-delete retention. Review bootstrap destroy plans (AWS 7, Azure 6 expected baseline objects) and apply only those exact plans from their valid migrated state.
9. Re-list account resources, scheduled deletions and delayed billing until project leftovers are understood. Preserve budgets and secured recovery evidence for the approved retention period. Do not delete owner local data or unrelated cloud resources to simplify the inventory.

Resource protections may intentionally prevent cleanup until the owner reviews their removal. [Bootstrap recovery mechanics](TERRAFORM_BOOTSTRAP_GUIDE.md), [cost model](COST_ESTIMATE.md). No command in this phase performed cleanup.
