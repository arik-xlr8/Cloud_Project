
locals {
  user_scope_id = uuidv5("dns", "tooth-fairy.access-as-user")
  ci_subjects = var.enable_github_federation ? {
    plan   = "${var.github_subject_prefix}:environment:terraform-plan"
    apply  = "${var.github_subject_prefix}:environment:production-infrastructure"
    deploy = "${var.github_subject_prefix}:environment:production-deployment"
  } : {}
  app_owners = concat([var.application_owner_object_id], var.enable_github_federation ? [azuread_service_principal.ci["apply"].object_id] : [])
}
resource "azuread_application" "api" {
  display_name     = "${local.prefix}-api"
  sign_in_audience = "AzureADMyOrg"
  owners           = local.app_owners
  # The dedicated identifier URI resource owns this property; do not erase it.
  lifecycle { ignore_changes = [identifier_uris] }
  api {
    requested_access_token_version = 2
    oauth2_permission_scope {
      id                         = local.user_scope_id
      value                      = "access_as_user"
      type                       = "User"
      enabled                    = true
      admin_consent_display_name = "Use Tooth Fairy"
      admin_consent_description  = "Use the explicitly linked Tooth Fairy account with its existing role."
      user_consent_display_name  = "Use Tooth Fairy"
      user_consent_description   = "Access the explicitly linked application account."
    }
  }
}
resource "azuread_application_identifier_uri" "api" {
  application_id = azuread_application.api.id
  identifier_uri = "api://${azuread_application.api.client_id}"
}
resource "azuread_service_principal" "api" {
  client_id = azuread_application.api.client_id
  owners    = local.app_owners
}
resource "azuread_application" "spa" {
  display_name                   = "${local.prefix}-spa"
  sign_in_audience               = "AzureADMyOrg"
  fallback_public_client_enabled = false
  owners                         = local.app_owners
  single_page_application { redirect_uris = [for origin in local.frontend_origins : "${origin}/auth-bridge.html"] }
  required_resource_access {
    resource_app_id = azuread_application.api.client_id
    resource_access {
      id   = local.user_scope_id
      type = "Scope"
    }
  }
}
resource "azuread_service_principal" "spa" {
  client_id = azuread_application.spa.client_id
  owners    = local.app_owners
}
resource "azuread_application_pre_authorized" "spa" {
  application_id       = azuread_application.api.id
  authorized_client_id = azuread_application.spa.client_id
  permission_ids       = [local.user_scope_id]
}
resource "azuread_application" "ci" {
  for_each         = local.ci_subjects
  display_name     = "${local.prefix}-github-${each.key}"
  sign_in_audience = "AzureADMyOrg"
  owners           = [var.application_owner_object_id]
}
resource "azuread_service_principal" "ci" {
  for_each  = local.ci_subjects
  client_id = azuread_application.ci[each.key].client_id
  owners    = [var.application_owner_object_id]
}
resource "azuread_application_federated_identity_credential" "ci" {
  for_each       = local.ci_subjects
  application_id = azuread_application.ci[each.key].id
  display_name   = "github-${each.key}"
  audiences      = ["api://AzureADTokenExchange"]
  issuer         = "https://token.actions.githubusercontent.com"
  subject        = each.value
}
resource "azurerm_role_assignment" "ci_reader" {
  for_each             = local.ci_subjects
  scope                = azurerm_resource_group.app.id
  role_definition_name = "Reader"
  principal_id         = azuread_service_principal.ci[each.key].object_id
}
data "azuread_service_principal" "graph" {
  count     = var.enable_github_federation ? 1 : 0
  client_id = "00000003-0000-0000-c000-000000000000"
}
resource "azuread_app_role_assignment" "ci_graph" {
  for_each            = var.enable_github_federation ? { plan = "Application.Read.All", apply = "Application.ReadWrite.OwnedBy" } : {}
  app_role_id         = data.azuread_service_principal.graph[0].app_role_ids[each.value]
  principal_object_id = azuread_service_principal.ci[each.key].object_id
  resource_object_id  = data.azuread_service_principal.graph[0].object_id
}
# Infrastructure identity can maintain this storage account, but cannot change
# IAM/Graph grants, federations, state infrastructure or purchase hosting SKUs.
resource "azurerm_role_definition" "frontend_configuration" {
  count             = var.enable_github_federation ? 1 : 0
  name              = "ToothFairy Frontend Configuration ${var.name_suffix}"
  scope             = azurerm_resource_group.app.id
  assignable_scopes = [azurerm_resource_group.app.id]
  permissions {
    actions = ["Microsoft.Storage/storageAccounts/read", "Microsoft.Storage/storageAccounts/write", "Microsoft.Storage/storageAccounts/blobServices/read", "Microsoft.Storage/storageAccounts/blobServices/write", "Microsoft.Storage/storageAccounts/blobServices/containers/read"]
  }
}
resource "azurerm_role_assignment" "ci_configuration" {
  count              = var.enable_github_federation ? 1 : 0
  scope              = azapi_resource.frontend.id
  role_definition_id = azurerm_role_definition.frontend_configuration[0].role_definition_resource_id
  principal_id       = azuread_service_principal.ci["apply"].object_id
}
output "ci_client_ids" { value = { for key, identity in azuread_application.ci : key => identity.client_id } }
output "ci_principal_ids" { value = { for key, identity in azuread_service_principal.ci : key => identity.object_id } }
output "api_client_id" { value = azuread_application.api.client_id }
output "api_scope" { value = "api://${azuread_application.api.client_id}/access_as_user" }
output "spa_client_id" { value = azuread_application.spa.client_id }
