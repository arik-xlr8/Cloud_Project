variable "aws_account_id" {
  type = string
  validation {
    condition     = can(regex("^[0-9]{12}$", var.aws_account_id))
    error_message = "Use the verified account supplied outside version control."
  }
}
variable "name_suffix" {
  type = string
  validation {
    condition     = can(regex("^[a-z0-9]{6,10}$", var.name_suffix))
    error_message = "Use the existing stable non-personal suffix."
  }
}
variable "azure_tenant_id" {
  type = string
}
variable "entra_api_client_id" {
  type = string
}
variable "frontend_origins" {
  type = list(string)
  validation {
    condition     = length(var.frontend_origins) > 0 && alltrue([for origin in var.frontend_origins : can(regex("^https://tfweb[a-z0-9]+\\.z[0-9]+\\.web\\.core\\.windows\\.net$", origin)) || origin == "https://toothfairy.project-domain.site"])
    error_message = "Only exact Azure Blob static website origins or the approved custom frontend are allowed."
  }
}
variable "enable_certificate" {
  type    = bool
  default = false
}
variable "activate_custom_domain" {
  type    = bool
  default = false
  validation {
    condition     = !var.activate_custom_domain || var.enable_certificate
    error_message = "Request the certificate and validate DNS before activating the API domain."
  }
}
variable "custom_api_domain" {
  type    = string
  default = "api.toothfairy.project-domain.site"
  validation {
    condition     = contains(["api.toothfairy.project-domain.site", "api-toothfairy.project-domain.site"], var.custom_api_domain)
    error_message = "Use one of the two owner-approved API domains."
  }
}
variable "runtime_permissions_boundary_arn" {
  type        = string
  default     = null
  description = "Set to the bootstrap boundary before activating infrastructure CI. Initial owner-only provisioning may leave it null."
  validation {
    condition     = var.runtime_permissions_boundary_arn == null || var.runtime_permissions_boundary_arn == "arn:aws:iam::${var.aws_account_id}:policy/tooth-fairy/bootstrap/tf-${var.name_suffix}-runtime-boundary"
    error_message = "Only the approved project's runtime boundary is accepted."
  }
}
