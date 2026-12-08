variable "aws_account_id" {
  type = string
  validation {
    condition     = can(regex("^[0-9]{12}$", var.aws_account_id))
    error_message = "Supply the verified target account privately."
  }
}
variable "name_suffix" {
  type = string
  validation {
    condition     = can(regex("^[a-z0-9]{6,10}$", var.name_suffix))
    error_message = "Use a stable non-personal 6-10 character suffix."
  }
}
variable "github_subject_prefix" {
  type = string
  validation {
    condition     = can(regex("^repo:arik-xlr8@[0-9]+/Cloud_Project@[0-9]+$", var.github_subject_prefix))
    error_message = "Use the exact verified immutable subject prefix."
  }
}
variable "enable_github_federation" {
  type    = bool
  default = false
}
variable "existing_github_oidc_provider_arn" {
  description = "Set only if a future recheck finds an existing GitHub provider. It is reused, never adopted or destroyed by this stack."
  type        = string
  default     = null
  validation {
    condition     = var.existing_github_oidc_provider_arn == null || var.existing_github_oidc_provider_arn == "arn:aws:iam::${var.aws_account_id}:oidc-provider/token.actions.githubusercontent.com"
    error_message = "Only this target account's exact GitHub Actions OIDC provider is accepted."
  }
}
locals {
  prefix     = "tf-${var.name_suffix}"
  app_bucket = "tf-images-${var.name_suffix}"
  tags       = { Project = "ToothFairy", Environment = "demo", ManagedBy = "Terraform", Owner = "project-owner", ReviewAfter = "2026-12-14" }
  subjects = var.enable_github_federation ? {
    plan   = "${var.github_subject_prefix}:environment:terraform-plan"
    apply  = "${var.github_subject_prefix}:environment:production-infrastructure"
    deploy = "${var.github_subject_prefix}:environment:production-deployment"
  } : {}
  oidc_arn = var.existing_github_oidc_provider_arn != null ? var.existing_github_oidc_provider_arn : try(aws_iam_openid_connect_provider.github[0].arn, "")
}
module "state" {
  source = "../../modules/private-bucket"
  name   = "tf-state-${var.name_suffix}"
  tags   = local.tags
}
resource "aws_s3_bucket_lifecycle_configuration" "state" {
  bucket = module.state.id
  rule {
    id     = "abort-incomplete-uploads"
    status = "Enabled"
    filter { prefix = "" }
    abort_incomplete_multipart_upload { days_after_initiation = 1 }
  }
  # Current and historical state versions are retained until authorized cleanup.
}
resource "aws_iam_openid_connect_provider" "github" {
  count          = var.enable_github_federation && var.existing_github_oidc_provider_arn == null ? 1 : 0
  url            = "https://token.actions.githubusercontent.com"
  client_id_list = ["sts.amazonaws.com"]
  tags           = local.tags
}
resource "aws_iam_role" "ci" {
  for_each             = local.subjects
  name                 = "${local.prefix}-github-${each.key}"
  path                 = "/tooth-fairy/bootstrap/"
  max_session_duration = 3600
  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect    = "Allow", Action = "sts:AssumeRoleWithWebIdentity"
      Principal = { Federated = local.oidc_arn }
      Condition = { StringEquals = {
        "token.actions.githubusercontent.com:aud" = "sts.amazonaws.com"
        "token.actions.githubusercontent.com:sub" = each.value
      } }
    }]
  })
}
resource "aws_iam_role_policy" "state" {
  for_each = local.subjects
  name     = "application-state-only"
  role     = aws_iam_role.ci[each.key].id
  policy = jsonencode({
    Version = "2012-10-17"
    Statement = concat([
      { Effect = "Allow", Action = ["s3:ListBucket"], Resource = module.state.arn,
      Condition = { StringLike = { "s3:prefix" = ["application/aws.tfstate", "application/aws.tfstate.tflock"] } } },
      { Effect = "Allow", Action = each.key == "apply" ? ["s3:GetObject", "s3:PutObject"] : ["s3:GetObject"], Resource = "${module.state.arn}/application/aws.tfstate" },
      { Effect = "Allow", Action = ["s3:GetObject", "s3:PutObject", "s3:DeleteObject"], Resource = "${module.state.arn}/application/aws.tfstate.tflock" }
    ])
  })
}
resource "aws_iam_role_policy" "plan" {
  for_each = local.subjects
  name     = "project-metadata-read"
  role     = aws_iam_role.ci[each.key].id
  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      { Effect = "Allow", Action = ["s3:GetBucket*", "s3:GetEncryptionConfiguration", "s3:GetLifecycleConfiguration", "s3:GetReplicationConfiguration", "s3:ListBucket"], Resource = "arn:aws:s3:::${local.app_bucket}" },
      { Effect = "Allow", Action = ["lambda:GetFunction", "lambda:GetFunctionConfiguration", "lambda:GetFunctionCodeSigningConfig", "lambda:GetPolicy", "lambda:ListTags", "lambda:ListVersionsByFunction", "lambda:GetFunctionConcurrency", "lambda:GetFunctionEventInvokeConfig"], Resource = "arn:aws:lambda:eu-north-1:${var.aws_account_id}:function:${local.prefix}-*" },
      { Effect = "Allow", Action = ["iam:GetRole", "iam:GetRolePolicy", "iam:ListRolePolicies", "iam:ListAttachedRolePolicies"], Resource = "arn:aws:iam::${var.aws_account_id}:role/tooth-fairy/runtime/${local.prefix}-*" },
      { Effect = "Allow", Action = ["secretsmanager:DescribeSecret", "secretsmanager:GetResourcePolicy"], Resource = "arn:aws:secretsmanager:eu-north-1:${var.aws_account_id}:secret:${local.prefix}-*" },
      { Effect = "Allow", Action = ["apigateway:GET"], Resource = "arn:aws:apigateway:eu-north-1::/apis*" },
      { Effect = "Allow", Action = ["logs:DescribeLogGroups"], Resource = "*", Condition = { StringEquals = { "aws:RequestedRegion" = "eu-north-1" } } },
      { Effect = "Allow", Action = ["logs:ListTagsForResource"], Resource = "arn:aws:logs:eu-north-1:${var.aws_account_id}:log-group:/aws/lambda/${local.prefix}-*" }
    ]
  })
}
resource "aws_iam_role_policy" "publish" {
  count = var.enable_github_federation ? 1 : 0
  name  = "lambda-artifact-publish"
  role  = aws_iam_role.ci["deploy"].id
  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect   = "Allow", Action = ["lambda:UpdateFunctionCode", "lambda:PublishVersion"]
      Resource = "arn:aws:lambda:eu-north-1:${var.aws_account_id}:function:${local.prefix}-*"
    }]
  })
}
output "state_bucket" { value = module.state.id }
output "ci_role_arns" { value = { for key, role in aws_iam_role.ci : key => role.arn } }
output "github_oidc_provider_arn" { value = local.oidc_arn }
