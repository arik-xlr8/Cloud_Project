"""2026-12-07 official regional list-price scenario, not measured cloud billing."""
import json

def estimate(days):
    month=days/30
    return {
        'App Service F1':0,
        'Cosmos provisioned free tier':0,
        'Key Vault':10_000*0.03/10_000,
        # 0.1 GB/500 writes/5,000 reads each: North Europe state, West Europe key ring.
        'Azure Blob state and keyring':(0.1*0.022+0.1*0.0196)*month+500*(0.05+0.054)/10_000+5_000*(0.004+0.0043)/10_000,
        'S3 images and state':1.1*0.023*month+10_000*0.005/1_000+20_000*0.0004/1_000,
        'Lambda':1_250*0.0000166667+11_000*0.20/1_000_000,
        'HTTP API':10_000*1.06/1_000_000,
        'Secrets Manager':0.40*month+1_000*0.05/10_000,
        'CloudWatch Logs':0.1*0.54+0.1*0.028*month,
        'AWS egress, before allowances':1*0.09,
        'Azure egress contingency':1*0.087,
        # Combined outbound bytes in both directions, not free internet egress.
        'Azure inter-region data':2*0.02,
        'GitHub standard public runners':0,
    }


def estimate_partial_state_only(days):
    """Phase 3B footprint after F1 rejection; conservative hypothetical usage."""
    month=days/30
    return {
        # Per-period activity is held constant; only retained storage is prorated.
        'Azure state Blob':0.1*0.022*month+1_000*0.05/10_000+10_000*0.004/10_000,
        'S3 state':0.1*0.023*month+500*0.005/1_000+1_000*0.0004/1_000,
        'Azure internet contingency':0.01*0.087,
        'AWS internet contingency':0.01*0.09,
        'Empty Azure application resource group':0,
    }


if __name__=='__main__':
    for days in (7,30):
        costs=estimate(days)
        azure=sum(costs[key] for key in ['Key Vault','Azure Blob state and keyring','Azure egress contingency','Azure inter-region data'])
        print(json.dumps({'days':days,'costsUsd':{k:round(v,6) for k,v in costs.items()},'grossUsd':round(sum(costs.values()),6),'azureCashBeforeEgressAllowanceUsd':round(azure,6),'awsEligibleCreditUseUsd':round(sum(costs.values())-azure,6)},indent=2))
    for days in (7,30):
        partial=estimate_partial_state_only(days)
        print(json.dumps({'scenario':'Phase 3B remaining state infrastructure only','days':days,'costsUsd':{k:round(v,6) for k,v in partial.items()},'grossUsd':round(sum(partial.values()),6),'idleStoragePerDayUsd':round((0.1*0.022+0.1*0.023)/30,6)},indent=2))
