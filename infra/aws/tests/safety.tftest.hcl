mock_provider "aws" {}
variables {
  aws_account_id      = "111111111111"
  name_suffix         = "demo1234"
  azure_tenant_id     = "22222222-2222-4222-8222-222222222222"
  entra_api_client_id = "33333333-3333-4333-8333-333333333333"
  frontend_origins    = ["https://tfwebdemo1234.z16.web.core.windows.net"]
}
run "dotnet_persistence_private_events_and_no_paid_baseline" {
  command = plan
  override_module {
    target          = module.images
    override_during = plan
    outputs         = { id = "tf-images-demo1234", arn = "arn:aws:s3:::tf-images-demo1234" }
  }
  override_resource {
    target          = aws_dynamodb_table.app
    override_during = plan
    values          = { arn = "arn:aws:dynamodb:eu-north-1:111111111111:table/tf-demo1234-records" }
  }
  override_resource {
    target          = aws_secretsmanager_secret.intent_signing
    override_during = plan
    values          = { arn = "arn:aws:secretsmanager:eu-north-1:111111111111:secret:tf-demo1234-intent-synthetic" }
  }
  override_resource {
    target          = aws_cloudwatch_log_group.function["processor"]
    override_during = plan
    values          = { arn = "arn:aws:logs:eu-north-1:111111111111:log-group:/aws/lambda/tf-demo1234-processor" }
  }
  assert {
    condition     = alltrue([for fn in aws_lambda_function.workflow : fn.runtime == "dotnet10" && fn.reserved_concurrent_executions == -1]) && aws_dynamodb_table.app.billing_mode == "PAY_PER_REQUEST" && aws_dynamodb_table.app.deletion_protection_enabled
    error_message = "Use real .NET 10 functions and protected DynamoDB with no provisioned idle capacity."
  }
  assert {
    condition     = one(aws_s3_bucket_notification.processor.lambda_function).filter_prefix == "incoming/" && aws_lambda_permission.s3.source_account == var.aws_account_id && aws_lambda_function_event_invoke_config.processor.maximum_retry_attempts == 2
    error_message = "Only incoming objects may trigger processing; bound the source and retries."
  }
  assert {
    condition     = aws_apigatewayv2_integration.app.payload_format_version == "2.0" && aws_apigatewayv2_stage.app.default_route_settings[0].throttling_rate_limit == 2 && length(aws_acm_certificate.api) == 0
    error_message = "Preserve HTTP API v2, bounded traffic and provider-URL fallback without a DNS dependency."
  }
  assert {
    condition     = aws_secretsmanager_secret.intent_signing.recovery_window_in_days == 7 && !contains(flatten([for statement in jsondecode(aws_iam_role_policy.runtime["processor"].policy).Statement : statement.Action]), "ssm:PutParameter")
    error_message = "Keep secret recovery and deny the image processor access to session key storage."
  }
}
run "reject_wildcard_cors" {
  command = plan
  variables { frontend_origins = ["*"] }
  expect_failures = [var.frontend_origins]
}
run "custom_hostname_is_explicitly_gated" {
  command = plan
  variables { enable_certificate = true }
  assert {
    condition     = length(aws_acm_certificate.api) == 1 && length(aws_apigatewayv2_domain_name.api) == 0
    error_message = "Certificate preparation must not activate the domain before manual DNS validation."
  }
}
run "reject_unapproved_api_hostname" {
  command = plan
  variables { custom_api_domain = "api.unrelated.example" }
  expect_failures = [var.custom_api_domain]
}
