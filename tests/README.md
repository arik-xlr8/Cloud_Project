# Tests

- Angular component/HTTP tests: `frontend/src/app/app.component.spec.ts`.
- API integration tests: `backend/CloudProject.Api.Tests`.
- Browser integration: `tests/e2e`, driven by `frontend/playwright.config.ts`; starts actual API and Angular servers and tests their proxy connection.
- No tests assert Azure/AWS availability. Cloud end-to-end evidence remains Phase 6.
- Turkish administrator initialization: filter backend tests with `ProductionInitialization|OperatorInitialization|TurkishUsername`; run only `frontend/src/app/auth/turkish-username.spec.ts` for login/admin Unicode transport. `scripts/Test-OperatorConsole.ps1` exercises the real Windows console using synthetic input in separate hidden processes, including CP 65001. It verifies the operator's Unicode reader without cloud calls or real credentials; evidence stays in ignored `.cache/`.

