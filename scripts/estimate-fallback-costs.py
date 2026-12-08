"""Phase 3B.3 planning only. No SDK calls, credentials, or resource operations.

USD before tax, promotional credits and metered free allowances. SWA Free and
its managed TLS remain zero-priced products. Same total activity in both periods;
only storage and secret-month charges scale with days. See the fallback plan.
"""
import importlib.util
import json
from pathlib import Path

spec = importlib.util.spec_from_file_location(
    "existing_costs", Path(__file__).with_name("estimate-cloud-costs.py")
)
existing = importlib.util.module_from_spec(spec)
spec.loader.exec_module(existing)


def estimate(days):
    month = days / 30
    return {
        "Existing state infrastructure": sum(existing.estimate_partial_state_only(days).values()),
        "Azure SWA Free and managed TLS": 0,
        "Lambda API and image processor": 12_000 * 0.0000166667 + 11_000 * 0.20 / 1_000_000,
        "HTTP API": 10_000 * 1.06 / 1_000_000,
        "DynamoDB Standard on-demand": 100_000 * 0.67 / 1_000_000 + 200_000 * 0.1345 / 1_000_000 + 1 * 0.269 * month,
        "S3 application objects and requests": 1 * 0.023 * month + 10_000 * 0.005 / 1_000 + 20_000 * 0.0004 / 1_000,
        "Secrets Manager one secret": 0.40 * month + 1_000 * 0.05 / 10_000,
        "SSM Standard parameters and standard throughput": 0,
        "KMS request reserve, no customer managed key": 10_000 * 0.03 / 10_000,
        "CloudWatch Logs": 0.1 * 0.54 + 0.1 * 0.028 * month,
        "AWS application internet egress": 1 * 0.09,
        "Regional API custom domain and integrated ACM public TLS": 0,
        "Existing domain incremental purchase and DNS records": 0,
        "GitHub public standard hosted runners": 0,
    }


if __name__ == "__main__":
    for days in (7, 30):
        costs = estimate(days)
        gross = sum(costs.values())
        # A/C have unresolved network/identity costs. This is explicitly a floor,
        # not a viable complete quote or authorization to provision them.
        a_floor = gross - costs["DynamoDB Standard on-demand"] + 0.087
        print(json.dumps({
            "scenario": "B: SWA Free / .NET Lambda / DynamoDB, proposed only",
            "days": days,
            "costsUsd": {k: round(v, 6) for k, v in costs.items()},
            "grossUsd": round(gross, 6),
            "planningReserveUsd": 0.20,
            "grossWithReserveUsd": round(gross + 0.20, 6),
            "A_incompleteLowerBoundUsd": round(a_floor, 6),
            "C_incompleteLowerBoundUsd": round(a_floor + 0.03, 6),
            "A_C_exclusions": "Unresolved runtime identity and restricted Cosmos network path; C also excludes frontend CDN/requests/transfer and its TLS region eligibility.",
        }, indent=2))
