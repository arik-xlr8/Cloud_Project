# Azure application root

Phase 4A has 10 managed objects: existing North Europe RG, dedicated keyless static storage/website, container-scoped operator publishing role and API/SPA Entra objects. [public verification summary](../../README.md#verification-and-evidence). No F1, Cosmos or Key Vault exists.

The account uses AzAPI 2.14 ARM `Microsoft.Storage/storageAccounts@2025-08-01` because AzureRM account Read calls ListKeys even with Shared Key disabled. This preserves Standard LRS/StorageV2 and exports only the real web endpoint. AzureRM 5.16 uses `storage_use_azuread=true` for the actual static website resource. The API application's `identifier_uris` is owned by its separate Terraform resource; parent lifecycle ignore covers only that field.

Use the existing private backend and stable `application_owner_object_id`. Normal state locking is required for operator plans/apply. `validate-terraform.py` creates isolated copies without state/private variables/backend metadata. Five Azure safety tests now cover the same service/security boundaries and absence of account-key retrieval. Federation remains false. Angular publication, initialization and GitHub activation require their next phase approval. [Hosting](../../docs/STATIC_FRONTEND_DEPLOYMENT.md).
