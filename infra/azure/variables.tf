variable "subscription_id" { type = string }
variable "tenant_id" { type = string }
variable "name_suffix" {
  type = string
  validation {
    condition     = can(regex("^[a-z0-9]{6,10}$", var.name_suffix))
    error_message = "Use the existing stable non-personal suffix."
  }
}
variable "location" {
  type    = string
  default = "northeurope"
  validation {
    condition     = var.location == "northeurope"
    error_message = "Preserve the existing application resource group's North Europe region."
  }
}
variable "custom_frontend_origin" {
  type    = string
  default = null
  validation {
    condition     = var.custom_frontend_origin == null || var.custom_frontend_origin == "https://toothfairy.project-domain.site"
    error_message = "Only the approved exact frontend hostname is accepted."
  }
}
variable "enable_github_federation" {
  type        = bool
  default     = false
  description = "Future owner activation only, after immutable OIDC subject and protected environments are verified."
}
variable "github_subject_prefix" {
  type = string
  validation {
    condition     = can(regex("^repo:arik-xlr8@[0-9]+/Cloud_Project@[0-9]+$", var.github_subject_prefix))
    error_message = "Use the exact verified immutable repository subject prefix, never a wildcard."
  }
}

variable "application_owner_object_id" {
  type        = string
  description = "Stable owner object ID; never derive ownership from the current CI caller."
}
