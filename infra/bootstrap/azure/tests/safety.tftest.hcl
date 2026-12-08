mock_provider "azurerm" {
  mock_data "azurerm_client_config" {
    defaults = { object_id = "11111111-1111-4111-8111-111111111111" }
  }
}
variables {
  subscription_id         = "11111111-1111-4111-8111-111111111111"
  tenant_id               = "22222222-2222-4222-8222-222222222222"
  name_suffix             = "demo1234"
  state_client_ipv4_cidrs = ["198.51.100.10/32"]
}
run "private_identity_only_state" {
  command = plan
  assert {
    condition     = !azurerm_storage_account.state.shared_access_key_enabled && !azurerm_storage_account.state.allow_nested_items_to_be_public && azurerm_storage_container.state.container_access_type == "private" && azurerm_storage_account.state.blob_properties[0].versioning_enabled
    error_message = "State must remain private, versioned and authenticated through Entra."
  }
  assert {
    condition     = !contains(one(azurerm_role_definition.state_writer.permissions).data_actions, "Microsoft.Storage/storageAccounts/blobServices/containers/blobs/delete")
    error_message = "State locking must not grant state deletion."
  }
}
run "ci_cannot_access_bootstrap_state" {
  command = plan
  variables {
    state_read_principal_ids  = ["22222222-2222-4222-8222-222222222222"]
    state_write_principal_ids = ["33333333-3333-4333-8333-333333333333"]
  }
  override_resource {
    target          = azurerm_storage_container.application
    override_during = plan
    values          = { id = "/subscriptions/test/resourceGroups/state/providers/Microsoft.Storage/storageAccounts/state/blobServices/default/containers/appstate" }
  }
  assert {
    condition     = azurerm_role_assignment.reader["22222222-2222-4222-8222-222222222222"].scope == azurerm_storage_container.application.id && azurerm_role_assignment.writer["33333333-3333-4333-8333-333333333333"].scope == azurerm_storage_container.application.id && azurerm_storage_container.application.name != azurerm_storage_container.state.name
    error_message = "CI read/write access must stop at the application container, excluding bootstrap state."
  }
}
