mock_provider "azapi" {}
mock_provider "azurerm" {
  mock_data "azurerm_client_config" { defaults = { object_id = "11111111-1111-4111-8111-111111111111" } }
}
mock_provider "azuread" {
  mock_data "azuread_client_config" { defaults = { object_id = "11111111-1111-4111-8111-111111111111" } }
  mock_data "azuread_service_principal" { defaults = { object_id = "33333333-3333-4333-8333-333333333333", app_role_ids = { "Application.Read.All" = "44444444-4444-4444-8444-444444444444", "Application.ReadWrite.OwnedBy" = "55555555-5555-4555-8555-555555555555" } } }
}
variables {
  subscription_id             = "11111111-1111-4111-8111-111111111111"
  tenant_id                   = "22222222-2222-4222-8222-222222222222"
  application_owner_object_id = "11111111-1111-4111-8111-111111111111"
  name_suffix                 = "demo1234"
  github_subject_prefix       = "repo:arik-xlr8@123/Cloud_Project@456"
}
run "keyless_public_assets_private_state_separation" {
  command = plan
  assert {
    condition     = azapi_resource.frontend.name == "tfwebdemo1234" && !azapi_resource.frontend.body.properties.allowSharedKeyAccess && !azapi_resource.frontend.body.properties.allowBlobPublicAccess && azapi_resource.frontend.body.properties.supportsHttpsTrafficOnly
    error_message = "Frontend must use a dedicated keyless HTTPS account, never state storage."
  }
  assert {
    condition     = azapi_resource.frontend.body.sku.name == "Standard_LRS" && azurerm_resource_group.app.location == "northeurope" && azurerm_storage_account_static_website.frontend.error_404_document == "index.html"
    error_message = "Keep the existing RG, low-cost LRS and Angular deep-link fallback."
  }
  assert {
    condition     = length(azuread_application_federated_identity_credential.ci) == 0 && length(azurerm_role_assignment.publisher) == 0
    error_message = "Cloud CI must remain disabled until owner activation."
  }
}
run "exact_protected_oidc_subjects" {
  command = plan
  variables { enable_github_federation = true }
  assert {
    condition     = azuread_application_federated_identity_credential.ci["apply"].subject == "repo:arik-xlr8@123/Cloud_Project@456:environment:production-infrastructure" && azuread_application_federated_identity_credential.ci["deploy"].subject == "repo:arik-xlr8@123/Cloud_Project@456:environment:production-deployment" && azurerm_role_assignment.publisher[0].role_definition_name == "Storage Blob Data Contributor"
    error_message = "Infrastructure and asset deployment must use separate protected identities."
  }
}
run "reject_wildcard_frontend" {
  command = plan
  variables { custom_frontend_origin = "https://*.project-domain.site" }
  expect_failures = [var.custom_frontend_origin]
}
run "preserve_existing_rg_region" {
  command = plan
  variables { location = "uksouth" }
  expect_failures = [var.location]
}

run "no_key_reading_or_broad_operator_data_access" {
  command = plan
  assert {
    condition     = azapi_resource.frontend.type == "Microsoft.Storage/storageAccounts@2025-08-01" && azapi_resource.frontend.response_export_values == ["properties.primaryEndpoints.web"] && !azapi_resource.frontend.body.properties.isLocalUserEnabled
    error_message = "Use ARM account reads exporting only the public endpoint; never ListKeys."
  }
  assert {
    condition     = azurerm_role_assignment.operator_publisher.role_definition_name == "Storage Blob Data Contributor" && azurerm_role_assignment.operator_publisher.principal_id == var.application_owner_object_id
    error_message = "Initial data publishing belongs only to the verified owner."
  }
}
