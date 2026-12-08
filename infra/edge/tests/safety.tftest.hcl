mock_provider "cloudflare" {}
variables {
  account_id   = "00000000000000000000000000000001"
  zone_id      = "00000000000000000000000000000002"
  azure_origin = "https://tfwebdemo1234.z16.web.core.windows.net"
}
run "only_the_approved_frontend_hostname" {
  command = plan
  assert {
    condition     = cloudflare_workers_custom_domain.frontend.hostname == "toothfairy.project-domain.site" && !cloudflare_workers_script.frontend.logpush && !cloudflare_workers_script.frontend.observability.enabled
    error_message = "Do not alter root/email or enable request logging."
  }
}
run "reject_insecure_or_unrelated_origin" {
  command = plan
  variables { azure_origin = "http://origin.example" }
  expect_failures = [var.azure_origin]
}
