using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using ToothFairy;
using Amazon.Lambda.AspNetCoreServer.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
builder.AddLocalApplication();
builder.Services.AddAWSLambdaHosting(LambdaEventSource.HttpApi);
builder.Services.AddOptions<ApplicationOptions>()
    .BindConfiguration("Application")
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Detail = null;
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    });
builder.Services.AddExceptionHandler<SafeExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseLocalApplication();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Local compatibility only; cloud Angular assets are deployed separately to Azure.
app.UseDefaultFiles();
app.UseStaticFiles();
app.MapGet("/api/health", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new HealthResponse("healthy", "cloud-project-api", "1"));
}).WithName("GetHealth").WithSummary("Process liveness only; does not check cloud services.");
app.Map("/api/{**path}", () => Results.NotFound());
if (File.Exists(Path.Combine(app.Environment.WebRootPath ?? "wwwroot", "index.html")))
{
    app.MapFallbackToFile("index.html");
}

app.Logger.LogInformation("Starting {ApplicationName}; phase {Phase}",
    app.Services.GetRequiredService<IOptions<ApplicationOptions>>().Value.Name, "2-local");
app.Run();

public sealed record HealthResponse(string Status, string Service, string Version);

public sealed class ApplicationOptions
{
    [Required, StringLength(80, MinimumLength = 1)]
    public string Name { get; init; } = string.Empty;
}

public partial class Program;
