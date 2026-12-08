mock_provider "aws" {}
variables {
  aws_account_id        = "111111111111"
  name_suffix           = "demo1234"
  github_subject_prefix = "repo:arik-xlr8@123/Cloud_Project@456"
}
run "ci_stays_disabled" {
  command = plan
  assert {
    condition     = length(aws_iam_role.ci) == 0 && length(aws_iam_openid_connect_provider.github) == 0
    error_message = "Do not activate cloud CI before repository protections."
  }
}
run "reuse_existing_oidc_and_bound_trust" {
  command = plan
  variables {
    enable_github_federation          = true
    existing_github_oidc_provider_arn = "arn:aws:iam::111111111111:oidc-provider/token.actions.githubusercontent.com"
  }
  assert {
    condition     = length(aws_iam_openid_connect_provider.github) == 0 && length(aws_iam_role.ci) == 3
    error_message = "Never duplicate or take ownership of an existing account OIDC provider."
  }
  assert {
    condition     = jsondecode(aws_iam_role.ci["deploy"].assume_role_policy).Statement[0].Condition.StringEquals["token.actions.githubusercontent.com:sub"] == "repo:arik-xlr8@123/Cloud_Project@456:environment:production-deployment"
    error_message = "Deployment trust must match the immutable repository and main branch exactly."
  }
}
run "reject_wildcard_trust" {
  command = plan
  variables { github_subject_prefix = "repo:arik-xlr8/Cloud_Project:*" }
  expect_failures = [var.github_subject_prefix]
}
run "reject_foreign_account_provider" {
  command = plan
  variables {
    existing_github_oidc_provider_arn = "arn:aws:iam::222222222222:oidc-provider/token.actions.githubusercontent.com"
  }
  expect_failures = [var.existing_github_oidc_provider_arn]
}
