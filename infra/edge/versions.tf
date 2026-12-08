terraform {
  backend "azurerm" {}
  required_version = ">= 1.17.3, < 1.18.0"
  required_providers {
    cloudflare = { source = "cloudflare/cloudflare", version = "= 5.30.0" }
  }
}
provider "cloudflare" {} # Future short-lived scoped API token, never stored here.
