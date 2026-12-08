variable "subscription_id" { type = string }
variable "tenant_id" { type = string }
variable "name_suffix" {
  type = string
  validation {
    condition     = can(regex("^[a-z0-9]{6,10}$", var.name_suffix))
    error_message = "Use a stable, non-personal 6-10 character lowercase suffix."
  }
}
variable "location" {
  type    = string
  default = "northeurope"
  validation {
    condition     = var.location == "northeurope"
    error_message = "Phase 3A verifies North Europe only; review another region before changing it."
  }
}
variable "state_read_principal_ids" {
  type    = set(string)
  default = []
}
variable "state_client_ipv4_cidrs" {
  description = "Approved operator and future trusted runner egress. Public hosted-runner access is not automatically allowed."
  type        = set(string)
  validation {
    condition     = length(var.state_client_ipv4_cidrs) > 0 && alltrue([for cidr in var.state_client_ipv4_cidrs : can(cidrnetmask(cidr)) && cidr != "0.0.0.0/0"])
    error_message = "State needs explicit trusted IPv4 CIDRs; never allow the whole internet."
  }
}
variable "state_write_principal_ids" {
  type    = set(string)
  default = []
}
data "azurerm_client_config" "operator" {}
locals {
  tags = { Project = "ToothFairy", Environment = "demo", ManagedBy = "Terraform", Owner = "project-owner", ReviewAfter = "2026-12-14" }
}

resource "azurerm_resource_group" "state" {
  name     = "tf-state-${var.name_suffix}"
  location = var.location
  tags     = local.tags
}
resource "azurerm_storage_account" "state" {
  name                              = "tfstate${var.name_suffix}"
  resource_group_name               = azurerm_resource_group.state.name
  location                          = var.location
  account_tier                      = "Standard"
  account_replication_type          = "LRS"
  account_kind                      = "StorageV2"
  access_tier                       = "Hot"
  min_tls_version                   = "TLS1_2"
  https_traffic_only_enabled        = true
  allow_nested_items_to_be_public   = false
  shared_access_key_enabled         = false
  default_to_oauth_authentication   = true
  cross_tenant_replication_enabled  = false
  infrastructure_encryption_enabled = true
  public_network_access             = "Enabled"
  network_rules {
    default_action = "Deny"
    bypass         = ["AzureServices"]
    ip_rules       = toset([for cidr in var.state_client_ipv4_cidrs : trimsuffix(cidr, "/32")])
  }
  tags = local.tags
  blob_properties {
    versioning_enabled = true
    delete_retention_policy { days = 7 }
    container_delete_retention_policy { days = 7 }
  }
}
resource "azurerm_storage_container" "state" {
  name                  = "tfstate"
  storage_account_id    = azurerm_storage_account.state.id
  container_access_type = "private"
}
resource "azurerm_storage_container" "application" {
  name                  = "appstate"
  storage_account_id    = azurerm_storage_account.state.id
  container_access_type = "private"
}

# Lease acquisition needs blob write. Do not grant state deletion to CI.
resource "azurerm_role_definition" "state_writer" {
  name              = "ToothFairy State Writer ${var.name_suffix}"
  scope             = azurerm_resource_group.state.id
  assignable_scopes = [azurerm_resource_group.state.id]
  permissions {
    actions = ["Microsoft.Storage/storageAccounts/blobServices/containers/read"]
    data_actions = [
      "Microsoft.Storage/storageAccounts/blobServices/containers/blobs/read",
      "Microsoft.Storage/storageAccounts/blobServices/containers/blobs/write"
    ]
  }
}
resource "azurerm_role_assignment" "writer" {
  for_each = setunion(var.state_write_principal_ids, toset([data.azurerm_client_config.operator.object_id]))
  # Only the operator can access both containers. CI cannot read bootstrap state.
  scope              = each.value == data.azurerm_client_config.operator.object_id ? azurerm_storage_account.state.id : azurerm_storage_container.application.id
  role_definition_id = azurerm_role_definition.state_writer.role_definition_resource_id
  principal_id       = each.value
}
resource "azurerm_role_assignment" "reader" {
  for_each             = var.state_read_principal_ids
  scope                = azurerm_storage_container.application.id
  role_definition_name = "Storage Blob Data Reader"
  principal_id         = each.value
}

output "resource_group_name" { value = azurerm_resource_group.state.name }
output "storage_account_name" { value = azurerm_storage_account.state.name }
output "container_name" { value = azurerm_storage_container.state.name }
output "application_container_name" { value = azurerm_storage_container.application.name }
output "container_resource_id" { value = azurerm_storage_container.state.id }
