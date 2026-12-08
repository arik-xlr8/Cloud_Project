# OPTIONAL. No activation in Phase 3C. Do not alter nameservers or root/email DNS.
variable "account_id" { type = string }
variable "zone_id" { type = string }
variable "azure_origin" {
  type = string
  validation {
    condition     = can(regex("^https://tfweb[a-z0-9]+\\.z[0-9]+\\.web\\.core\\.windows\\.net$", var.azure_origin))
    error_message = "Use the exact Azure provider-assigned HTTPS origin without a trailing slash."
  }
}
resource "cloudflare_workers_script" "frontend" {
  account_id         = var.account_id
  script_name        = "tooth-fairy-static-proxy"
  main_module        = "static-proxy.mjs"
  content            = file("${path.module}/../../functions/edge/static-proxy.mjs")
  compatibility_date = "2026-12-07"
  bindings           = [{ name = "AZURE_ORIGIN", type = "plain_text", text = var.azure_origin }]
  logpush            = false
  observability      = { enabled = false }
  # Omit paid usage_model/limits. Activation requires a verified Workers Free plan.
}
resource "cloudflare_workers_custom_domain" "frontend" {
  account_id       = var.account_id
  zone_id          = var.zone_id
  hostname         = "toothfairy.project-domain.site"
  service          = cloudflare_workers_script.frontend.script_name
  enabled          = true
  previews_enabled = false
}
