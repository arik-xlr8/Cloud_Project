# Workflow boundaries

ci.yml performs local checks. cloud-plan.yml and cloud-deploy.yml require protected environments, activation variables and explicit dispatch gates. Phase 5 activation is authorized; see the verification report for actual run status. No workflow ran remotely in the historical Phase 3C.

See [CI/CD](../../docs/CI_CD_PLAN.md) for exact OIDC subjects, plan/apply/publish role separation, trusted runner, private plan review and activation prerequisites. No permanent deployment credentials or Cloudflare token belong in Actions.
