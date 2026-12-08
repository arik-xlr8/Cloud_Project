using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Amazon.AspNetCore.DataProtection.SSM;
using Amazon.Runtime;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using ToothFairy;
using Xunit;

public sealed class MemorySsm : AmazonSimpleSystemsManagementClient
{
    public List<PutParameterRequest> Writes {get;}=[];
    public MemorySsm():base(new BasicAWSCredentials("localtest","localtest"),new AmazonSimpleSystemsManagementConfig{ServiceURL="http://127.0.0.1:1",AuthenticationRegion="eu-north-1"}){}
    public override Task<PutParameterResponse> PutParameterAsync(PutParameterRequest request,CancellationToken cancellationToken=default){Writes.Add(request);return Task.FromResult(new PutParameterResponse{Version=1});}
    public override Task<GetParametersByPathResponse> GetParametersByPathAsync(GetParametersByPathRequest request,CancellationToken cancellationToken=default){Assert.True(request.WithDecryption);return Task.FromResult(new GetParametersByPathResponse{Parameters=Writes.Select(w=>new Parameter{Name=w.Name,Value=w.Value,Type=w.Type}).ToList()});}
}

public sealed class ServerlessAuthenticationTests
{
    public static CloudOptions Options()=>new(){Enabled=true,TableName="local-table",BucketName="local-images",UploadSecretArn="local-secret",DataProtectionPrefix="/toothfairy/test/keys",AllowedOrigins=["https://frontend.example"],CookieOrigins=["https://frontend.example"],EntraTenantId="10000000-0000-0000-0000-000000000001",EntraAudience="20000000-0000-0000-0000-000000000002"};
    private static IdentityService Production(ApiFixture f){f.Store.Write(t=>{foreach(var u in t.All<User>(StoreTransaction.Identity)){u.DemoCredential=false;t.Put(StoreTransaction.Identity,u,f.Clock.Now);}return 0;});return new IdentityService(f.Store,f.Clock,Options());}

    [Fact] public void Memory_bearer_rotates_once_and_replay_revokes_family_across_instances()
    {
        using var f=new ApiFixture();var identity=Production(f);var grant=identity.MakeBearer(identity.Login("gözler",f.DoctorPassword,"local-test"));
        Assert.Equal(TimeSpan.FromMinutes(5),grant.AccessExpiresAt-f.Clock.Now);Assert.Throws<DomainException>(()=>identity.Authenticate(grant.AccessToken));
        f.Clock.Now=f.Clock.Now.AddMinutes(6);Assert.Throws<DomainException>(()=>identity.Authenticate(grant.AccessToken,true));
        var next=new IdentityService(f.Store,f.Clock,Options()).RefreshBearer(grant.RefreshToken);Assert.Equal(grant.Actor.Session.AbsoluteExpiresAt,next.Actor.Session.AbsoluteExpiresAt);
        Assert.Equal(grant.Actor.User.Id,identity.Authenticate(next.AccessToken,true).User.Id);
        Assert.Throws<DomainException>(()=>identity.RefreshBearer(grant.RefreshToken));Assert.Throws<DomainException>(()=>identity.Authenticate(next.AccessToken,true));
    }
    [Fact] public void Bearer_absolute_week_reset_disabled_accounts_and_demo_credentials_fail_closed()
    {
        using var f=new ApiFixture();var identity=Production(f);var grant=identity.MakeBearer(identity.Login("gözler",f.DoctorPassword,"local-test"));
        f.Clock.Now=f.Clock.Now.AddDays(7);Assert.Throws<DomainException>(()=>identity.RefreshBearer(grant.RefreshToken));
        var other=identity.MakeBearer(identity.Login("gözler",f.DoctorPassword,"local-test"));var password=ApiFixture.Secret();identity.ChangePassword(other.Actor,f.DoctorPassword,password,password);Assert.Throws<DomainException>(()=>identity.RefreshBearer(other.RefreshToken));
        var third=identity.MakeBearer(identity.Login("gözler",password,"local-test"));f.Store.Write(t=>{var user=t.Need<User>(StoreTransaction.Identity,third.Actor.User.Id);user.IsActive=false;t.Put(StoreTransaction.Identity,user,f.Clock.Now);return 0;});Assert.Throws<DomainException>(()=>identity.RefreshBearer(third.RefreshToken));
        using var demo=new ApiFixture();Assert.Throws<DomainException>(()=>new IdentityService(demo.Store,demo.Clock,Options()).Login("gözler",demo.DoctorPassword,"local-test"));
    }
    [Fact] public void Entra_requires_explicit_recent_password_link_and_matching_persistent_subject()
    {
        using var f=new ApiFixture();var identity=Production(f);var external=new ExternalIdentity(Options().EntraTenantId,Guid.NewGuid().ToString(),f.Clock.Now);
        Assert.Throws<DomainException>(()=>identity.ExternalLogin(external));var local=identity.Login("gözler",f.DoctorPassword,"local-test");identity.LinkExternal(local.Actor,external);
        var entra=identity.MakeBearer(identity.ExternalLogin(external));Assert.Equal(local.Actor.User.Id,entra.Actor.User.Id);
        Assert.Equal(409,Assert.Throws<DomainException>(()=>identity.LinkExternal(local.Actor,external with{ObjectId=Guid.NewGuid().ToString()})).Status);
        Assert.Throws<DomainException>(()=>identity.RefreshBearer(entra.RefreshToken));var next=identity.RefreshBearer(entra.RefreshToken,external);identity.ValidateExternalBinding(next.Actor,external);
        Assert.Throws<DomainException>(()=>identity.ValidateExternalBinding(next.Actor,external with{ObjectId=Guid.NewGuid().ToString()}));
        var admin=identity.Login("arık",f.AdminPassword,"local-test");Assert.Equal(409,Assert.Throws<DomainException>(()=>identity.LinkExternal(admin.Actor,external)).Status);
        f.Clock.Now=f.Clock.Now.AddMinutes(6);Assert.Equal(403,Assert.Throws<DomainException>(()=>identity.LinkExternal(local.Actor,external)).Status);
    }
    [Theory][InlineData("valid",true)][InlineData("audience",false)][InlineData("tenant",false)][InlineData("issuer",false)][InlineData("expired",false)][InlineData("scope",false)][InlineData("signature",false)]
    public async Task Entra_validates_real_RSA_signature_and_every_required_claim(string change,bool accepted)
    {
        var options=Options();using var rsa=RSA.Create(2048);using var other=RSA.Create(2048);var key=new RsaSecurityKey(rsa){KeyId="local-test"};
        var metadata=new OpenIdConnectConfiguration();metadata.SigningKeys.Add(key);
        var validator=new EntraTokenValidator(options,new StaticConfigurationManager<OpenIdConnectConfiguration>(metadata));
        var issuer=$"https://login.microsoftonline.com/{options.EntraTenantId}/v2.0";var now=DateTime.UtcNow;var oid=Guid.NewGuid().ToString();
        var jwt=new JwtSecurityToken(change=="issuer"?"https://invalid.example":issuer,change=="audience"?Guid.NewGuid().ToString():options.EntraAudience,
            [new Claim("tid",change=="tenant"?Guid.NewGuid().ToString():options.EntraTenantId),new Claim("oid",oid),new Claim("ver","2.0"),new Claim("iat",new DateTimeOffset(now.AddMinutes(-10)).ToUnixTimeSeconds().ToString(),ClaimValueTypes.Integer64),new Claim("scp",change=="scope"?"wrong_scope":"access_as_user")],now.AddMinutes(-10),change=="expired"?now.AddMinutes(-5):now.AddMinutes(5),new SigningCredentials(change=="signature"?new RsaSecurityKey(other){KeyId="local-test"}:key,SecurityAlgorithms.RsaSha256));
        var token=new JwtSecurityTokenHandler().WriteToken(jwt);
        if(accepted)Assert.Equal(oid,(await validator.Validate(token)).ObjectId);else Assert.Equal(401,(await Assert.ThrowsAsync<DomainException>(()=>validator.Validate(token))).Status);
    }
    [Fact] public void Data_protection_survives_replacement_with_encrypted_standard_SSM_keys()
    {
        using var ssm=new MemorySsm();ServiceProvider Build(){var s=new ServiceCollection();s.AddLogging();s.AddSingleton<IAmazonSimpleSystemsManagement>(ssm);s.AddDataProtection().SetApplicationName("ToothFairy.Cloud.v1").PersistKeysToAWSSystemsManager("/toothfairy/test/keys",o=>{o.KMSKeyId="alias/aws/ssm";o.TierStorageMode=TierStorageMode.StandardOnly;});return s.BuildServiceProvider();}
        using var first=Build();var protectedValue=first.GetRequiredService<IDataProtectionProvider>().CreateProtector("cursor").Protect("synthetic");
        using var replacement=Build();Assert.Equal("synthetic",replacement.GetRequiredService<IDataProtectionProvider>().CreateProtector("cursor").Unprotect(protectedValue));
        Assert.NotEmpty(ssm.Writes);Assert.All(ssm.Writes,w=>{Assert.Equal(ParameterType.SecureString,w.Type);Assert.Equal(ParameterTier.Standard,w.Tier);Assert.Equal("alias/aws/ssm",w.KeyId);Assert.StartsWith("/toothfairy/test/keys/",w.Name);});
    }
    [Fact] public void Old_Entra_token_cannot_create_a_new_session_after_password_change_or_account_reactivation()
    {
        using var f=new ApiFixture();var identity=Production(f);var local=identity.Login("gözler",f.DoctorPassword,"local-test");
        var external=new ExternalIdentity(Options().EntraTenantId,Guid.NewGuid().ToString(),f.Clock.Now);identity.LinkExternal(local.Actor,external);
        var old=identity.ExternalLogin(external);f.Clock.Now=f.Clock.Now.AddMinutes(1);var password=ApiFixture.Secret();identity.ChangePassword(local.Actor,f.DoctorPassword,password,password);
        Assert.Throws<DomainException>(()=>identity.Authenticate(old.Handle));Assert.Equal(401,Assert.Throws<DomainException>(()=>identity.ExternalLogin(external)).Status);
        f.Clock.Now=f.Clock.Now.AddMinutes(1);var fresh=external with{IssuedAt=f.Clock.Now};Assert.Equal(local.Actor.User.Id,identity.ExternalLogin(fresh).Actor.User.Id);
        var admin=identity.Login("arık",f.AdminPassword,"local-test");var user=f.Store.Read(t=>t.Need<User>(StoreTransaction.Identity,local.Actor.User.Id));
        identity.SetActive(admin.Actor,user.Id,user.Etag,false);user=f.Store.Read(t=>t.Need<User>(StoreTransaction.Identity,user.Id));identity.SetActive(admin.Actor,user.Id,user.Etag,true);
        Assert.Equal(401,Assert.Throws<DomainException>(()=>identity.ExternalLogin(fresh)).Status);
    }
    [Fact] public async Task Cloud_HTTP_pipeline_enforces_origins_refresh_roles_owner_and_cookie_CSRF()
    {
        using var f=new ApiFixture();Production(f);using var ssm=new MemorySsm();var options=Options();
        var builder=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Production",ContentRootPath=Path.GetTempPath()});builder.WebHost.UseTestServer();builder.Logging.ClearProviders();
        builder.Configuration["Cloud:Enabled"]="true";builder.Configuration["Local:Enabled"]="false";
        foreach(var pair in new Dictionary<string,string>{{"TableName",options.TableName},{"BucketName",options.BucketName},{"UploadSecretArn",options.UploadSecretArn},{"DataProtectionPrefix",options.DataProtectionPrefix},{"AllowedOrigins:0",options.AllowedOrigins[0]},{"CookieOrigins:0",options.CookieOrigins[0]},{"EntraTenantId",options.EntraTenantId},{"EntraAudience",options.EntraAudience}})builder.Configuration["Cloud:"+pair.Key]=pair.Value;
        builder.AddLocalApplication();builder.Services.RemoveAll<IDocumentStore>();builder.Services.AddSingleton(f.Store);builder.Services.RemoveAll<TimeProvider>();builder.Services.AddSingleton<TimeProvider>(f.Clock);builder.Services.RemoveAll<IAmazonSimpleSystemsManagement>();builder.Services.AddSingleton<IAmazonSimpleSystemsManagement>(ssm);
        await using var app=builder.Build();app.UseLocalApplication();await app.StartAsync();using var c=app.GetTestClient();c.BaseAddress=new Uri("https://api.example");c.DefaultRequestHeaders.Add("Origin","https://frontend.example");c.DefaultRequestHeaders.Add("X-Session-Transport","bearer");
        var login=await c.PostAsJsonAsync("/api/v1/auth/login",new{username="gözler",password=f.DoctorPassword});login.EnsureSuccessStatusCode();Assert.False(login.Headers.Contains("Set-Cookie"));var session=await login.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        c.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",session.GetProperty("accessToken").GetString());Assert.Equal(HttpStatusCode.Forbidden,(await c.GetAsync("/api/v1/admin/users")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync("/api/v1/patients/foreign")).StatusCode);
        c.DefaultRequestHeaders.Remove("Origin");c.DefaultRequestHeaders.Add("Origin","https://evil.example");Assert.Equal(HttpStatusCode.Forbidden,(await c.GetAsync("/api/v1/auth/me")).StatusCode);
        c.DefaultRequestHeaders.Remove("Origin");c.DefaultRequestHeaders.Add("Origin","https://frontend.example");c.DefaultRequestHeaders.Authorization=null;f.Clock.Now=f.Clock.Now.AddMinutes(6);
        (await c.PostAsJsonAsync("/api/v1/auth/refresh",new{refreshToken=session.GetProperty("refreshToken").GetString()})).EnsureSuccessStatusCode();
        c.DefaultRequestHeaders.Remove("X-Session-Transport");Assert.Equal(HttpStatusCode.Forbidden,(await c.PostAsJsonAsync("/api/v1/auth/login",new{username="gözler",password=f.DoctorPassword})).StatusCode);
        using var preflight=new HttpRequestMessage(HttpMethod.Options,"/api/v1/auth/login");preflight.Headers.Add("Access-Control-Request-Method","POST");preflight.Headers.Add("Access-Control-Request-Headers","content-type,x-session-transport");var cors=await c.SendAsync(preflight);Assert.Equal("https://frontend.example",cors.Headers.GetValues("Access-Control-Allow-Origin").Single());
        await app.StopAsync();
    }
}
