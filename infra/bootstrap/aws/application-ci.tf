# Disabled conditional additions only. Existing state bucket resources untouched.
variable "application_api_id" {
  type        = string
  default     = null
  description = "Set after the initial approved operator provisioning, before infrastructure CI activation."
  validation {
    condition     = var.application_api_id == null || can(regex("^[a-z0-9]+$", var.application_api_id))
    error_message = "Use the exact existing HTTP API ID."
  }
}
resource "aws_iam_policy" "runtime_boundary" {
  count = var.enable_github_federation ? 1 : 0
  name  = "${local.prefix}-runtime-boundary"
  path  = "/tooth-fairy/bootstrap/"
  policy = jsonencode({ Version = "2012-10-17", Statement = [
    { Effect = "Allow", Action = ["logs:CreateLogStream", "logs:PutLogEvents"], Resource = "arn:aws:logs:eu-north-1:${var.aws_account_id}:log-group:/aws/lambda/${local.prefix}-*:*" },
    { Effect = "Allow", Action = ["dynamodb:GetItem", "dynamodb:Query", "dynamodb:PutItem", "dynamodb:UpdateItem", "dynamodb:DeleteItem", "dynamodb:ConditionCheckItem"], Resource = "arn:aws:dynamodb:eu-north-1:${var.aws_account_id}:table/${local.prefix}-records" },
    { Effect = "Allow", Action = ["s3:GetObjectVersion", "s3:PutObject", "s3:DeleteObject", "s3:DeleteObjectVersion"], Resource = [for prefix in ["incoming", "originals", "thumbnails"] : "arn:aws:s3:::${local.app_bucket}/${prefix}/*"] },
    { Effect = "Allow", Action = ["s3:ListBucketVersions"], Resource = "arn:aws:s3:::${local.app_bucket}", Condition = { StringLike = { "s3:prefix" = ["incoming/*", "originals/*", "thumbnails/*"] } } },
    { Effect = "Allow", Action = ["secretsmanager:GetSecretValue"], Resource = "arn:aws:secretsmanager:eu-north-1:${var.aws_account_id}:secret:${local.prefix}-upload-intent-signing-*" },
    { Effect = "Allow", Action = ["ssm:GetParametersByPath", "ssm:PutParameter"], Resource = "arn:aws:ssm:eu-north-1:${var.aws_account_id}:parameter/toothfairy/${var.name_suffix}/data-protection/*" },
    { Effect = "Allow", Action = ["kms:Encrypt", "kms:Decrypt"], Resource = "arn:aws:kms:eu-north-1:${var.aws_account_id}:key/*", Condition = { StringEquals = { "kms:ViaService" = "ssm.eu-north-1.amazonaws.com" }, StringLike = { "kms:EncryptionContext:PARAMETER_ARN" = "arn:aws:ssm:eu-north-1:${var.aws_account_id}:parameter/toothfairy/${var.name_suffix}/data-protection/*" } } }
  ] })
}
resource "aws_iam_role_policy" "application_metadata" {
  for_each = local.subjects
  role     = aws_iam_role.ci[each.key].id
  name     = "serverless-application-metadata"
  policy = jsonencode({ Version = "2012-10-17", Statement = [
    { Effect = "Allow", Action = ["dynamodb:DescribeTable", "dynamodb:DescribeContinuousBackups", "dynamodb:DescribeTimeToLive", "dynamodb:ListTagsOfResource"], Resource = "arn:aws:dynamodb:eu-north-1:${var.aws_account_id}:table/${local.prefix}-records" },
    { Effect = "Allow", Action = ["logs:ListTagsForResource"], Resource = ["arn:aws:logs:eu-north-1:${var.aws_account_id}:log-group:/aws/apigateway/${local.prefix}-*", "arn:aws:logs:eu-north-1:${var.aws_account_id}:log-group:/aws/lambda/${local.prefix}-*"] },
    { Effect = "Allow", Action = ["acm:DescribeCertificate", "acm:ListTagsForCertificate"], Resource = "arn:aws:acm:eu-north-1:${var.aws_account_id}:certificate/*" },
    { Effect = "Allow", Action = ["apigateway:GET"], Resource = "arn:aws:apigateway:eu-north-1::/domainnames/*" }
  ] })
}
resource "aws_iam_role_policy" "application_apply" {
  count = var.enable_github_federation && var.application_api_id != null ? 1 : 0
  role  = aws_iam_role.ci["apply"].id
  name  = "bounded-application-maintenance"
  policy = jsonencode({ Version = "2012-10-17", Statement = [
    { Effect = "Allow", Action = ["s3:CreateBucket", "s3:PutBucketVersioning", "s3:PutBucketPublicAccessBlock", "s3:PutBucketOwnershipControls", "s3:PutEncryptionConfiguration", "s3:PutBucketPolicy", "s3:PutBucketCORS", "s3:PutLifecycleConfiguration", "s3:PutBucketNotification", "s3:PutBucketTagging"], Resource = "arn:aws:s3:::${local.app_bucket}" },
    { Effect = "Allow", Action = ["dynamodb:CreateTable", "dynamodb:UpdateTable", "dynamodb:UpdateContinuousBackups", "dynamodb:TagResource", "dynamodb:UntagResource"], Resource = "arn:aws:dynamodb:eu-north-1:${var.aws_account_id}:table/${local.prefix}-records" },
    { Effect = "Allow", Action = ["lambda:CreateFunction", "lambda:UpdateFunctionCode", "lambda:UpdateFunctionConfiguration", "lambda:PublishVersion", "lambda:AddPermission", "lambda:RemovePermission", "lambda:PutFunctionEventInvokeConfig", "lambda:TagResource", "lambda:UntagResource"], Resource = "arn:aws:lambda:eu-north-1:${var.aws_account_id}:function:${local.prefix}-*" },
    { Effect = "Allow", Action = ["iam:CreateRole"], Resource = "arn:aws:iam::${var.aws_account_id}:role/tooth-fairy/runtime/${local.prefix}-*", Condition = { ArnEquals = { "iam:PermissionsBoundary" = aws_iam_policy.runtime_boundary[0].arn } } },
    { Effect = "Allow", Action = ["iam:PutRolePolicy", "iam:DeleteRolePolicy", "iam:UpdateAssumeRolePolicy", "iam:TagRole", "iam:UntagRole"], Resource = "arn:aws:iam::${var.aws_account_id}:role/tooth-fairy/runtime/${local.prefix}-*" },
    { Effect = "Allow", Action = ["iam:PassRole"], Resource = "arn:aws:iam::${var.aws_account_id}:role/tooth-fairy/runtime/${local.prefix}-*", Condition = { StringEquals = { "iam:PassedToService" = "lambda.amazonaws.com" } } },
    { Effect = "Allow", Action = ["secretsmanager:TagResource", "secretsmanager:UntagResource"], Resource = "arn:aws:secretsmanager:eu-north-1:${var.aws_account_id}:secret:${local.prefix}-upload-intent-signing-*" },
    { Effect = "Allow", Action = ["logs:CreateLogGroup", "logs:PutRetentionPolicy", "logs:TagResource", "logs:UntagResource"], Resource = ["arn:aws:logs:eu-north-1:${var.aws_account_id}:log-group:/aws/lambda/${local.prefix}-*", "arn:aws:logs:eu-north-1:${var.aws_account_id}:log-group:/aws/apigateway/${local.prefix}-*"] },
    { Effect = "Allow", Action = ["apigateway:PATCH", "apigateway:POST", "apigateway:PUT", "apigateway:DELETE"], Resource = ["arn:aws:apigateway:eu-north-1::/apis/${var.application_api_id}", "arn:aws:apigateway:eu-north-1::/apis/${var.application_api_id}/*"] }
  ] })
}
output "runtime_permissions_boundary_arn" { value = try(aws_iam_policy.runtime_boundary[0].arn, null) }
