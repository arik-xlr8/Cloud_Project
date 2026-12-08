using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.AspNetCoreServer;
using Amazon.Lambda.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using Xunit;

public sealed class LocalLambdaContext : ILambdaContext
{
    public string AwsRequestId=>"synthetic-request";
    public IClientContext ClientContext=>null!;
    public string FunctionName=>"local-transport-test";
    public string FunctionVersion=>"test";
    public ICognitoIdentity Identity=>null!;
    public string InvokedFunctionArn=>"local-test";
    public ILambdaLogger Logger {get;}=new QuietLogger();
    public string LogGroupName=>"local-test";
    public string LogStreamName=>"local-test";
    public int MemoryLimitInMB=>512;
    public TimeSpan RemainingTime=>TimeSpan.FromSeconds(60);
    private sealed class QuietLogger : ILambdaLogger {public void Log(string message){}public void LogLine(string message){}}
}
public sealed class TransportLambda : APIGatewayHttpApiV2ProxyFunction
{
    protected override void Init(IWebHostBuilder builder)=>builder.ConfigureAppConfiguration((_,config)=>config.AddInMemoryCollection(new Dictionary<string,string?>{{"AllowedHosts","local.execute-api.eu-north-1.amazonaws.com"}})).ConfigureLogging(l=>l.ClearProviders()).Configure(app=>app.Run(async c=>{
        c.Response.Cookies.Append("__Host-SessionTest","synthetic",new CookieOptions{HttpOnly=true,Secure=true,Path="/",SameSite=SameSiteMode.Lax});
        c.Response.Cookies.Append("__Host-CsrfTest","synthetic",new CookieOptions{HttpOnly=true,Secure=true,Path="/",SameSite=SameSiteMode.Strict});
        await c.Response.WriteAsJsonAsync(new{c.Request.IsHttps,ip=c.Connection.RemoteIpAddress?.ToString(),session=c.Request.Cookies["__Host-SessionTest"],c.Request.Path});
    }));
}
public sealed class LambdaTransportTests
{
    [Fact] public async Task Real_AWS_v2_adapter_preserves_secure_cookies_path_and_gateway_source_IP()
    {
        var lambda=new TransportLambda();var request=JsonSerializer.Deserialize<APIGatewayHttpApiV2ProxyRequest>("""
        {"version":"2.0","routeKey":"$default","rawPath":"/api/v1/auth/me","rawQueryString":"","cookies":["__Host-SessionTest=synthetic"],"headers":{"host":"local.execute-api.eu-north-1.amazonaws.com","x-forwarded-proto":"https","x-forwarded-for":"192.0.2.99"},"requestContext":{"accountId":"local","apiId":"local","domainName":"local.execute-api.eu-north-1.amazonaws.com","http":{"method":"GET","path":"/api/v1/auth/me","protocol":"HTTP/1.1","sourceIp":"198.51.100.10","userAgent":"synthetic"},"requestId":"synthetic","routeKey":"$default","stage":"$default"},"isBase64Encoded":false}
        """,new JsonSerializerOptions{PropertyNameCaseInsensitive=true})!;
        var result=await lambda.FunctionHandlerAsync(request,new LocalLambdaContext());Assert.True(result.StatusCode==200,result.Body);
        using var body=JsonDocument.Parse(result.Body);Assert.True(body.RootElement.GetProperty("isHttps").GetBoolean());Assert.Equal("198.51.100.10",body.RootElement.GetProperty("ip").GetString());Assert.Equal("synthetic",body.RootElement.GetProperty("session").GetString());
        Assert.Equal(2,result.Cookies.Length);Assert.All(result.Cookies,c=>{Assert.Contains("secure",c);Assert.Contains("httponly",c);});
    }
}
