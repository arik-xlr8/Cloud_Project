"""Verify actual workload identities without logging account IDs or credentials."""
import json, os, subprocess

def read(command):
    result = subprocess.run(command, capture_output=True)
    if result.returncode:
        raise SystemExit('OIDC identity inspection failed; no credential details printed.')
    return json.loads(result.stdout)

azure = read(['az', 'account', 'show', '--output', 'json', '--only-show-errors'])
aws = read(['aws', 'sts', 'get-caller-identity', '--output', 'json', '--no-cli-pager'])
expected_role = os.environ['EXPECTED_AWS_ROLE_ARN'].rsplit('/', 1)[1]
checks = [
    azure['id'] == os.environ['ARM_SUBSCRIPTION_ID'],
    azure['tenantId'] == os.environ['ARM_TENANT_ID'],
    azure['user']['type'] == 'servicePrincipal',
    azure['user']['name'] == os.environ['ARM_CLIENT_ID'],
    aws['Account'] == os.environ['AWS_ACCOUNT_ID'],
    ':assumed-role/' + expected_role + '/' in aws['Arn'],
    bool(os.environ.get('AWS_SESSION_TOKEN')),
    os.environ.get('GITHUB_ACTIONS') == 'true',
]
if not all(checks):
    raise SystemExit('OIDC workload identity guard failed; no identifiers printed.')
print('VERIFIED: Azure workload service principal and AWS temporary assumed role match this protected job.')
