# Phase 3A: validate locally; init the remote backend only after approved bootstrap.
terraform {
  backend "azurerm" {}
  required_version = ">= 1.17.3, < 1.18.0"

  required_providers {
    azapi = {
      source  = "Azure/azapi"
      version = "~> 2.14.0"
    }
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 5.16.0"
    }
    azuread = {
      source  = "hashicorp/azuread"
      version = "~> 3.10.0"
    }
  }
}

provider "azurerm" {
  subscription_id                 = var.subscription_id
  tenant_id                       = var.tenant_id
  resource_provider_registrations = "none"
  storage_use_azuread             = true
  features {}
}
provider "azuread" { tenant_id = var.tenant_id }


provider "azapi" {
  subscription_id = var.subscription_id
  tenant_id       = var.tenant_id
}
