using Microsoft.AspNetCore.Diagnostics;

public sealed class SafeExceptionHandler(ILogger<SafeExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        // Never log exception messages, request bodies, headers, or tokens.
        logger.LogError("Unhandled {ExceptionType}; trace {TraceId}", exception.GetType().Name, context.TraceIdentifier);
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await Results.Problem(statusCode: 500, title: "Beklenmeyen bir hata oluştu. Yeniden deneyin.")
            .ExecuteAsync(context);
        return true;
    }
}
