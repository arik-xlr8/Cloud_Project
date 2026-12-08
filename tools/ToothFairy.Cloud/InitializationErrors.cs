using Amazon.DynamoDBv2.Model;
using Amazon.Runtime;
using ToothFairy;

namespace ToothFairy.CloudOperator;

public enum InitializationStage { Configuration, Authentication, SecretMetadata, SecretWrite, AdministratorInput, TableMetadata, AdministratorWrite }
public enum InitializationGuard { Project, Account, Table, InteractiveConsole, TemporaryCredentials, SecretAlreadyInitialized }
public sealed class InitializationGuardException(InitializationGuard guard) : Exception
{
    public InitializationGuard Guard {get;}=guard;
}

public static class InitializationErrors
{
    // Never interpolate exception messages, inner exceptions, supplied values, AWS payloads,
    // transaction items or stack traces. Codes and descriptions are an explicit allowlist.
    public static string Format(Exception error,InitializationStage stage)
    {
        var detail=error switch
        {
            DomainException d=>d.Code switch
            {
                "invalid_username"=>"VALIDATION/invalid_username: Use 3-64 Unicode letters/digits, dot, underscore or hyphen. Turkish letters are supported.",
                "weak_password"=>"VALIDATION/weak_password: Use 12-128 characters with uppercase, lowercase, a digit and a non-whitespace symbol; exclude the username (Turkish case-insensitive).",
                "password_mismatch"=>"VALIDATION/password_mismatch: Password and confirmation differ. Re-enter both using hidden input.",
                "validation"=>"VALIDATION/invalid_display_name: Display name must contain 1-100 characters after trimming.",
                "already_initialized"=>"GUARD/already_initialized: An account already exists. Stop; do not delete or repeat initialization.",
                "cloud_only"=>"CONFIG/cloud_disabled: Cloud.Enabled must be true.",
                "store_busy"=>"STORAGE/store_busy: Directory is locked or changed concurrently. Inspect initialization state before retrying.",
                "duplicate"=>"GUARD/duplicate_username: Username is already allocated. Inspect initialization state before retrying.",
                _=>"VALIDATION/rejected: A validation or application guard rejected the request."
            },
            InitializationGuardException g=>g.Guard switch
            {
                InitializationGuard.Project=>"CONFIG/project_guard: Resource names do not match the approved project.",
                InitializationGuard.Account=>"CONFIG/account_guard: CLI account or secret resource does not match the approved account.",
                InitializationGuard.Table=>"CONFIG/table_guard: DynamoDB table does not match the exact approved account, region and name.",
                InitializationGuard.InteractiveConsole=>"INPUT/interactive_required: Run in an interactive console; never pass a password as an argument, environment variable or file.",
                InitializationGuard.TemporaryCredentials=>"AUTH/temporary_credentials: Existing AWS CLI temporary authentication is unavailable. Renew the browser session if needed.",
                InitializationGuard.SecretAlreadyInitialized=>"GUARD/secret_already_initialized: Existing secret version preserved. Do not repeat secret initialization.",
                _=>"GUARD/rejected: Configuration guard rejected the request."
            },
            AmazonServiceException a=>Cloud(a),
            AmazonClientException=>"CLOUD/client_error: AWS SDK credential, network or client operation failed.",
            HttpRequestException=>"CLOUD/network_error: AWS connection failed.",
            OperationCanceledException=>"CLOUD/timeout: Operation was canceled or timed out.",
            _ when stage==InitializationStage.Configuration=>"CONFIG/invalid_configuration: Private configuration could not be loaded or validated.",
            _ when stage==InitializationStage.Authentication=>"AUTH/temporary_credentials: CLI authentication or credential export could not be validated.",
            _=>"INTERNAL/unexpected_error: Unexpected operator failure; details withheld."
        };
        var uncertain=stage is InitializationStage.AdministratorWrite or InitializationStage.SecretWrite && error is not DomainException
            ? " Write outcome may be unknown: inspect state before retrying; never repeat secret initialization automatically."
            : "";
        return $"Initialization failed at {stage}. {detail}{uncertain} No input, credential or secret value was printed.";
    }

    private static string Cloud(AmazonServiceException error)
    {
        var code=error.ErrorCode switch
        {
            "AccessDeniedException" or "AccessDenied"=>"access_denied",
            "ExpiredTokenException" or "ExpiredToken"=>"expired_credentials",
            "UnrecognizedClientException" or "InvalidClientTokenId" or "InvalidSignatureException"=>"invalid_credentials",
            "ResourceNotFoundException"=>"resource_not_found",
            "ValidationException"=>"request_validation",
            "TransactionCanceledException"=>"transaction_canceled",
            "TransactionConflictException" or "TransactionInProgressException"=>"transaction_conflict",
            "ProvisionedThroughputExceededException" or "ThrottlingException" or "RequestLimitExceeded"=>"throttled",
            "InternalServerError" or "ServiceUnavailableException"=>"service_unavailable",
            _=>"service_error"
        };
        var reasons=error is TransactionCanceledException tx
            ? string.Join(",",(tx.CancellationReasons??[]).Select(r=>r.Code switch
              {"None"=>"none","ConditionalCheckFailed"=>"condition_failed","TransactionConflict"=>"conflict","ValidationError"=>"validation","ProvisionedThroughputExceeded"=>"capacity","ThrottlingError"=>"throttled",_=>"other"}).Distinct())
            : "";
        return $"CLOUD/{code}: HTTP {(int)error.StatusCode}."+(reasons.Length>0?$" Transaction categories: {reasons}.":"");
    }
}
