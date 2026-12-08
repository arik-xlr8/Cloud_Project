locals {
  prefix          = "tf-${var.name_suffix}"
  tags            = { Project = "ToothFairy", Environment = "demo", ManagedBy = "Terraform", Owner = "project-owner", ReviewAfter = "2026-12-14" }
  functions       = { api = { memory = 512, timeout = 28, handler = "CloudProject.Api" }, processor = { memory = 1024, timeout = 60, handler = "ToothFairy.ImageProcessor::ToothFairy.ImageProcessor.Function::Handle" } }
  key_prefix      = "/toothfairy/${var.name_suffix}/data-protection"
  object_prefixes = ["incoming", "originals", "thumbnails"]
}
resource "aws_dynamodb_table" "app" {
  name                        = "${local.prefix}-records"
  billing_mode                = "PAY_PER_REQUEST"
  hash_key                    = "pk"
  range_key                   = "sk"
  table_class                 = "STANDARD"
  deletion_protection_enabled = true
  attribute {
    name = "pk"
    type = "S"
  }
  attribute {
    name = "sk"
    type = "S"
  }
  # Strong primary-table materialized indexes are committed with the clinical
  # rows. Eventual GSI reads must never decide appointment or username uniqueness.
  on_demand_throughput {
    max_read_request_units  = 100
    max_write_request_units = 100
  }
  server_side_encryption { enabled = true }
  point_in_time_recovery { enabled = false }
  tags = local.tags
  lifecycle { prevent_destroy = true }
}
module "images" {
  source = "../modules/private-bucket"
  name   = "tf-images-${var.name_suffix}"
  tags   = local.tags
}
resource "aws_s3_bucket_cors_configuration" "images" {
  bucket = module.images.id
  cors_rule {
    allowed_headers = ["Content-Type", "x-amz-checksum-sha256", "x-amz-checksum-algorithm", "x-amz-meta-intent", "x-amz-server-side-encryption"]
    allowed_methods = ["POST", "GET", "HEAD"]
    allowed_origins = var.frontend_origins
    expose_headers  = ["ETag", "x-amz-version-id"]
    max_age_seconds = 300
  }
}
resource "aws_s3_bucket_lifecycle_configuration" "images" {
  bucket = module.images.id
  rule {
    id     = "abort-incomplete"
    status = "Enabled"
    filter { prefix = "" }
    abort_incomplete_multipart_upload { days_after_initiation = 1 }
  }
  rule {
    id     = "expire-unprocessed-incoming"
    status = "Enabled"
    filter { prefix = "incoming/" }
    expiration { days = 1 }
    noncurrent_version_expiration { noncurrent_days = 1 }
  }
  # Accepted versions never expire behind persistent metadata.
}
resource "aws_secretsmanager_secret" "intent_signing" {
  name                    = "${local.prefix}-upload-intent-signing"
  description             = "HMAC upload intent key; initialized securely outside Terraform after explicit provisioning approval."
  recovery_window_in_days = 7
  tags                    = local.tags
}
# DP keys are SecureString Standard parameters created by the API at first use,
# under this IAM-restricted prefix, encrypted with AWS-managed alias/aws/ssm.
# No key value, refresh handle or password is put in Terraform state/environment.
resource "aws_iam_role" "runtime" {
  for_each             = local.functions
  name                 = "${local.prefix}-${each.key}"
  path                 = "/tooth-fairy/runtime/"
  permissions_boundary = var.runtime_permissions_boundary_arn
  assume_role_policy   = jsonencode({ Version = "2012-10-17", Statement = [{ Effect = "Allow", Principal = { Service = "lambda.amazonaws.com" }, Action = "sts:AssumeRole" }] })
}
resource "aws_cloudwatch_log_group" "function" {
  for_each          = local.functions
  name              = "/aws/lambda/${local.prefix}-${each.key}"
  retention_in_days = 7
  tags              = local.tags
}
resource "aws_iam_role_policy" "runtime" {
  for_each = local.functions
  name     = "application-data-only"
  role     = aws_iam_role.runtime[each.key].id
  policy = jsonencode({ Version = "2012-10-17", Statement = concat([
    { Effect = "Allow", Action = ["logs:CreateLogStream", "logs:PutLogEvents"], Resource = "${aws_cloudwatch_log_group.function[each.key].arn}:*" },
    { Effect = "Allow", Action = ["dynamodb:GetItem", "dynamodb:Query", "dynamodb:PutItem", "dynamodb:UpdateItem", "dynamodb:DeleteItem", "dynamodb:ConditionCheckItem"], Resource = aws_dynamodb_table.app.arn },
    { Effect = "Allow", Action = ["secretsmanager:GetSecretValue"], Resource = aws_secretsmanager_secret.intent_signing.arn },
    { Effect = "Allow", Action = ["s3:DeleteObject", "s3:DeleteObjectVersion"], Resource = [for p in local.object_prefixes : "${module.images.arn}/${p}/*"] },
    { Effect = "Allow", Action = ["s3:ListBucketVersions"], Resource = module.images.arn, Condition = { StringLike = { "s3:prefix" = [for p in local.object_prefixes : "${p}/*"] } } }
    ], jsondecode(each.key == "api" ? jsonencode([
      { Effect = "Allow", Action = ["s3:PutObject"], Resource = "${module.images.arn}/incoming/*" },
      { Effect = "Allow", Action = ["s3:GetObjectVersion"], Resource = ["${module.images.arn}/originals/*", "${module.images.arn}/thumbnails/*"] },
      { Effect = "Allow", Action = ["ssm:GetParametersByPath", "ssm:PutParameter"], Resource = "arn:aws:ssm:eu-north-1:${var.aws_account_id}:parameter${local.key_prefix}/*" },
      { Effect = "Allow", Action = ["kms:Encrypt", "kms:Decrypt"], Resource = "arn:aws:kms:eu-north-1:${var.aws_account_id}:key/*", Condition = { StringEquals = { "kms:ViaService" = "ssm.eu-north-1.amazonaws.com" }, StringLike = { "kms:EncryptionContext:PARAMETER_ARN" = "arn:aws:ssm:eu-north-1:${var.aws_account_id}:parameter${local.key_prefix}/*" } } }
      ]) : jsonencode([
      { Effect = "Allow", Action = ["s3:GetObjectVersion"], Resource = "${module.images.arn}/incoming/*" },
      { Effect = "Allow", Action = ["s3:PutObject"], Resource = ["${module.images.arn}/originals/*", "${module.images.arn}/thumbnails/*"] }
  ]))) })
}
resource "aws_lambda_function" "workflow" {
  for_each                       = local.functions
  function_name                  = "${local.prefix}-${each.key}"
  role                           = aws_iam_role.runtime[each.key].arn
  runtime                        = "dotnet10"
  architectures                  = ["x86_64"]
  handler                        = each.value.handler
  filename                       = "${path.module}/../../.cache/lambda/${each.key}.zip"
  source_code_hash               = filebase64sha256("${path.module}/../../.cache/lambda/${each.key}.zip")
  memory_size                    = each.value.memory
  timeout                        = each.value.timeout
  reserved_concurrent_executions = -1
  publish                        = true
  ephemeral_storage { size = 512 }
  environment {
    variables = merge({
      ASPNETCORE_ENVIRONMENT        = "Production", "Local__Enabled" = "false", "Application__Name" = "Tooth Fairy",
      "Cloud__Enabled"              = "true", "Cloud__Region" = "eu-north-1", "Cloud__TableName" = aws_dynamodb_table.app.name,
      "Cloud__BucketName"           = module.images.id, "Cloud__UploadSecretArn" = aws_secretsmanager_secret.intent_signing.arn,
      "Cloud__DataProtectionPrefix" = local.key_prefix, "Cloud__EntraTenantId" = var.azure_tenant_id, "Cloud__EntraAudience" = var.entra_api_client_id,
      AllowedHosts                  = join(";", concat([trimprefix(aws_apigatewayv2_api.app.api_endpoint, "https://")], var.activate_custom_domain ? [var.custom_api_domain] : []))
      }, { for i, origin in var.frontend_origins : "Cloud__AllowedOrigins__${i}" => origin },
    var.activate_custom_domain && contains(var.frontend_origins, "https://toothfairy.project-domain.site") ? { "Cloud__CookieOrigins__0" = "https://toothfairy.project-domain.site" } : {})
  }
  depends_on = [aws_iam_role_policy.runtime, aws_cloudwatch_log_group.function]
  tags       = local.tags
}
resource "aws_lambda_function_event_invoke_config" "processor" {
  function_name                = aws_lambda_function.workflow["processor"].function_name
  maximum_event_age_in_seconds = 3600
  maximum_retry_attempts       = 2
}
resource "aws_lambda_permission" "s3" {
  statement_id   = "S3IncomingOnly"
  action         = "lambda:InvokeFunction"
  function_name  = aws_lambda_function.workflow["processor"].function_name
  principal      = "s3.amazonaws.com"
  source_arn     = module.images.arn
  source_account = var.aws_account_id
}
resource "aws_s3_bucket_notification" "processor" {
  bucket = module.images.id
  lambda_function {
    lambda_function_arn = aws_lambda_function.workflow["processor"].arn
    events              = ["s3:ObjectCreated:*"]
    filter_prefix       = "incoming/"
  }
  depends_on = [aws_lambda_permission.s3]
}
resource "aws_apigatewayv2_api" "app" {
  name          = "${local.prefix}-api"
  protocol_type = "HTTP"
  # CORS is enforced by the ASP.NET pipeline, including cookie/Entra binding.
  # The gateway cannot use a JWT-only authorizer for local opaque sessions.
  tags = local.tags
}
resource "aws_apigatewayv2_integration" "app" {
  api_id                 = aws_apigatewayv2_api.app.id
  integration_type       = "AWS_PROXY"
  integration_uri        = aws_lambda_function.workflow["api"].invoke_arn
  payload_format_version = "2.0"
  timeout_milliseconds   = 29000
}
resource "aws_apigatewayv2_route" "app" {
  api_id             = aws_apigatewayv2_api.app.id
  route_key          = "$default"
  target             = "integrations/${aws_apigatewayv2_integration.app.id}"
  authorization_type = "NONE" # Mandatory per-route authentication is in ASP.NET.
}
resource "aws_cloudwatch_log_group" "api" {
  name              = "/aws/apigateway/${local.prefix}-api"
  retention_in_days = 7
  tags              = local.tags
}
resource "aws_apigatewayv2_stage" "app" {
  api_id      = aws_apigatewayv2_api.app.id
  name        = "$default"
  auto_deploy = true
  default_route_settings {
    throttling_burst_limit   = 5
    throttling_rate_limit    = 2
    detailed_metrics_enabled = false
  }
  access_log_settings {
    destination_arn = aws_cloudwatch_log_group.api.arn
    format          = jsonencode({ requestId = "$context.requestId", status = "$context.status", responseLength = "$context.responseLength" })
  }
  tags = local.tags
}
resource "aws_lambda_permission" "api" {
  statement_id   = "ApplicationHttpApi"
  action         = "lambda:InvokeFunction"
  function_name  = aws_lambda_function.workflow["api"].function_name
  principal      = "apigateway.amazonaws.com"
  source_arn     = "${aws_apigatewayv2_api.app.execution_arn}/*/*"
  source_account = var.aws_account_id
}
resource "aws_acm_certificate" "api" {
  count             = var.enable_certificate ? 1 : 0
  domain_name       = var.custom_api_domain
  validation_method = "DNS"
  lifecycle { create_before_destroy = true }
  tags = local.tags
}
resource "aws_acm_certificate_validation" "api" {
  count                   = var.activate_custom_domain ? 1 : 0
  certificate_arn         = aws_acm_certificate.api[0].arn
  validation_record_fqdns = [for record in aws_acm_certificate.api[0].domain_validation_options : record.resource_record_name]
}
resource "aws_apigatewayv2_domain_name" "api" {
  count       = var.activate_custom_domain ? 1 : 0
  domain_name = var.custom_api_domain
  domain_name_configuration {
    certificate_arn = aws_acm_certificate_validation.api[0].certificate_arn
    endpoint_type   = "REGIONAL"
    security_policy = "TLS_1_2"
  }
  tags = local.tags
}
resource "aws_apigatewayv2_api_mapping" "api" {
  count       = var.activate_custom_domain ? 1 : 0
  api_id      = aws_apigatewayv2_api.app.id
  domain_name = aws_apigatewayv2_domain_name.api[0].id
  stage       = aws_apigatewayv2_stage.app.id
}
output "api_origin" { value = var.activate_custom_domain ? "https://${var.custom_api_domain}" : aws_apigatewayv2_api.app.api_endpoint }
output "provider_api_origin" { value = aws_apigatewayv2_api.app.api_endpoint }
output "api_id" { value = aws_apigatewayv2_api.app.id }
output "image_bucket_name" { value = module.images.id }
output "table_name" { value = aws_dynamodb_table.app.name }
output "intent_signing_secret_arn" { value = aws_secretsmanager_secret.intent_signing.arn }
output "data_protection_prefix" { value = local.key_prefix }
output "function_names" { value = { for name, fn in aws_lambda_function.workflow : name => fn.function_name } }
output "certificate_dns_records" { value = var.enable_certificate ? [for record in aws_acm_certificate.api[0].domain_validation_options : { type = record.resource_record_type, name = record.resource_record_name, value = record.resource_record_value, ttl = 300, proxy = false }] : [] }
output "api_dns_record" { value = var.activate_custom_domain ? { type = "CNAME", name = var.custom_api_domain, value = aws_apigatewayv2_domain_name.api[0].domain_name_configuration[0].target_domain_name, ttl = 300, proxy = false } : null }
