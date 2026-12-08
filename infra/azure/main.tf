
locals {
  prefix           = "tf-${var.name_suffix}"
  tags             = { Project = "ToothFairy", Environment = "demo", ManagedBy = "Terraform", Owner = "project-owner", ReviewAfter = "2026-12-14" }
  app_origin       = trimsuffix(azapi_resource.frontend.output.properties.primaryEndpoints.web, "/")
  frontend_origins = concat([local.app_origin], var.custom_frontend_origin == null ? [] : [var.custom_frontend_origin])
}
# This is the ONLY application resource already present in remote state.
resource "azurerm_resource_group" "app" {
  name     = local.prefix
  location = var.location
  tags     = local.tags
  lifecycle { prevent_destroy = true }
}
# AzureRM's account Read unconditionally calls ListKeys and persists credentials.
# ARM GET/PUT through AzAPI preserves the same account without reading keys.
resource "azapi_resource" "frontend" {
  type      = "Microsoft.Storage/storageAccounts@2025-08-01"
  name      = "tfweb${var.name_suffix}"
  parent_id = azurerm_resource_group.app.id
  location  = var.location
  tags      = local.tags
  body = {
    kind = "StorageV2"
    sku  = { name = "Standard_LRS" }
    properties = {
      accessTier                   = "Hot"
      minimumTlsVersion            = "TLS1_2"
      supportsHttpsTrafficOnly     = true
      allowSharedKeyAccess         = false
      defaultToOAuthAuthentication = true
      allowBlobPublicAccess        = false
      allowCrossTenantReplication  = false
      publicNetworkAccess          = "Enabled"
      isHnsEnabled                 = false
      isLocalUserEnabled           = false
      isSftpEnabled                = false
      networkAcls                  = { bypass = "AzureServices", defaultAction = "Allow", ipRules = [], virtualNetworkRules = [] }
      encryption = {
        keySource                       = "Microsoft.Storage"
        requireInfrastructureEncryption = true
        services                        = { blob = { enabled = true, keyType = "Account" }, file = { enabled = true, keyType = "Account" } }
      }
    }
  }
  response_export_values = ["properties.primaryEndpoints.web"]
  lifecycle { prevent_destroy = true }
}
# AzureRM 5.16 uses AccountsDataPlaneClient with Azure AD support for this resource.
# Public static assets only; this account NEVER contains state or clinical files.
resource "azurerm_storage_account_static_website" "frontend" {
  storage_account_id = azapi_resource.frontend.id
  index_document     = "index.html"
  error_404_document = "index.html"
}
# Initial owner publishing/verification uses Entra, scoped to public assets only.
# This is independent of the still-disabled future GitHub publishing identity.
resource "azurerm_role_assignment" "operator_publisher" {
  scope                = "${azapi_resource.frontend.id}/blobServices/default/containers/$web"
  role_definition_name = "Storage Blob Data Contributor"
  principal_id         = var.application_owner_object_id
  depends_on           = [azurerm_storage_account_static_website.frontend]
}
resource "azurerm_role_assignment" "publisher" {
  count                = var.enable_github_federation ? 1 : 0
  scope                = "${azapi_resource.frontend.id}/blobServices/default/containers/$web"
  role_definition_name = "Storage Blob Data Contributor"
  principal_id         = azuread_service_principal.ci["deploy"].object_id
  depends_on           = [azurerm_storage_account_static_website.frontend]
}
output "app_origin" { value = local.app_origin }
output "frontend_origins" { value = local.frontend_origins }
output "storage_account_name" { value = azapi_resource.frontend.name }
output "frontend_origin_host" { value = trimprefix(trimsuffix(azapi_resource.frontend.output.properties.primaryEndpoints.web, "/"), "https://") }
output "entra_tenant_id" { value = var.tenant_id }

