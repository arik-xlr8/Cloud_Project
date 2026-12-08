using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ToothFairy;
using Xunit;

public sealed class IdentityTests
{
    [Fact] public async Task RealLoginSecureCookieAndLogout()
    {
        using var f=new ApiFixture();using var c=f.Client();await ApiFixture.Csrf(c);
        var login=await c.PostAsJsonAsync("/api/v1/auth/login",new{username=" GÖZLER ",password=f.DoctorPassword});
        Assert.Equal(HttpStatusCode.OK,login.StatusCode);var cookie=string.Join(";",login.Headers.GetValues("Set-Cookie"));Assert.Contains("secure",cookie);Assert.Contains("httponly",cookie);Assert.Contains("__Host-ToothFairySession",cookie);
        var sessionCookie=Microsoft.Net.Http.Headers.SetCookieHeaderValue.Parse(login.Headers.GetValues("Set-Cookie").Single(value=>value.StartsWith(IdentityService.CookieName+"=",StringComparison.Ordinal)));
        Assert.Equal(TimeSpan.FromDays(7),sessionCookie.MaxAge);
        var sessionBody=await login.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal(f.Clock.Now.AddDays(7),sessionBody.GetProperty("sessionExpiresAt").GetDateTimeOffset());
        var body=await login.Content.ReadAsStringAsync();Assert.DoesNotContain("passwordHash",body,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain(f.DoctorPassword,body);Assert.DoesNotContain("\"password\":",body,StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.OK,(await c.GetAsync("/api/v1/auth/me")).StatusCode);
        await ApiFixture.Csrf(c);Assert.Equal(HttpStatusCode.NoContent,(await c.PostAsJsonAsync("/api/v1/auth/logout",new{})).StatusCode);Assert.Equal(HttpStatusCode.Unauthorized,(await c.GetAsync("/api/v1/auth/me")).StatusCode);
    }
    [Fact] public async Task CsrfAndCrossOriginRequestsAreDenied()
    {
        using var f=new ApiFixture();using var c=f.Client();
        Assert.Equal(HttpStatusCode.Forbidden,(await c.PostAsJsonAsync("/api/v1/auth/login",new{username="gözler",password=f.DoctorPassword})).StatusCode);
        await ApiFixture.Csrf(c);c.DefaultRequestHeaders.Remove("Origin");c.DefaultRequestHeaders.Add("Origin","https://untrusted.invalid");
        Assert.Equal(HttpStatusCode.Forbidden,(await c.PostAsJsonAsync("/api/v1/auth/login",new{username="gözler",password=f.DoctorPassword})).StatusCode);
    }
    [Fact] public async Task InvalidBearerNeverFallsBackAndRoleIsServerOwned()
    {
        using var f=new ApiFixture();using var c=await f.Login();
        Assert.Equal(HttpStatusCode.Forbidden,(await c.GetAsync("/api/v1/admin/users")).StatusCode);
        c.DefaultRequestHeaders.Add("Authorization","Bearer invalid");Assert.Equal(HttpStatusCode.Unauthorized,(await c.GetAsync("/api/v1/auth/me")).StatusCode);
    }
    [Fact] public async Task AdminCreatesEmptyOrthodontistAndRejectsRoleInjection()
    {
        using var f=new ApiFixture();using var c=await f.Login(true);var p=ApiFixture.Secret();
        var r=await c.PostAsJsonAsync("/api/v1/admin/users",new{username="test.hekim",displayName="Demo Hekim",password=p,confirmPassword=p,isActive=true});r.EnsureSuccessStatusCode();
        var u=await r.Content.ReadFromJsonAsync<JsonElement>();Assert.Equal("Orthodontist",u.GetProperty("role").GetString());Assert.True(u.GetProperty("mustChangePassword").GetBoolean());
        Assert.Empty(f.Store.Read(t=>t.All<Patient>(u.GetProperty("id").GetString()!)));
        var forged=await c.PostAsJsonAsync("/api/v1/admin/users",new{username="test.bad",displayName="Demo",password=p,confirmPassword=p,isActive=true,role="Administrator"});Assert.Equal(HttpStatusCode.BadRequest,forged.StatusCode);
    }
    [Fact] public async Task ResetDeactivateReactivateCannotReviveSessions()
    {
        using var f=new ApiFixture();using var doctor=await f.Login();using var admin=await f.Login(true);
        var user=f.Store.Read(t=>t.All<User>(StoreTransaction.Identity).Single(u=>u.Role=="Orthodontist"));
        admin.DefaultRequestHeaders.TryAddWithoutValidation("If-Match",user.Etag);
        admin.DefaultRequestHeaders.Remove("Idempotency-Key");admin.DefaultRequestHeaders.Add("Idempotency-Key",Guid.NewGuid().ToString());Assert.Equal(HttpStatusCode.OK,(await admin.PostAsJsonAsync($"/api/v1/admin/users/{user.Id}/status",new{isActive=false})).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await doctor.GetAsync("/api/v1/auth/me")).StatusCode);
        user=f.Store.Read(t=>t.Need<User>(StoreTransaction.Identity,user.Id));admin.DefaultRequestHeaders.Remove("If-Match");admin.DefaultRequestHeaders.TryAddWithoutValidation("If-Match",user.Etag);
        admin.DefaultRequestHeaders.Remove("Idempotency-Key");admin.DefaultRequestHeaders.Add("Idempotency-Key",Guid.NewGuid().ToString());(await admin.PostAsJsonAsync($"/api/v1/admin/users/{user.Id}/status",new{isActive=true})).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized,(await doctor.GetAsync("/api/v1/auth/me")).StatusCode);
        using var fresh=await f.Login();user=f.Store.Read(t=>t.Need<User>(StoreTransaction.Identity,user.Id));admin.DefaultRequestHeaders.Remove("If-Match");admin.DefaultRequestHeaders.TryAddWithoutValidation("If-Match",user.Etag);var p=ApiFixture.Secret();
        Assert.Equal(HttpStatusCode.NoContent,(await admin.PostAsJsonAsync($"/api/v1/admin/users/{user.Id}/reset-password",new{temporaryPassword=p,confirmPassword=p})).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await fresh.GetAsync("/api/v1/auth/me")).StatusCode);
        Assert.Contains(f.Store.Read(t=>t.All<SecurityAudit>(StoreTransaction.Identity)),a=>a.Action=="password_reset");
    }
    [Fact] public async Task LastAdministratorCannotBeDisabled()
    {
        using var f=new ApiFixture();using var c=await f.Login(true);var u=f.Store.Read(t=>t.All<User>(StoreTransaction.Identity).Single(x=>x.Role=="Administrator"));c.DefaultRequestHeaders.TryAddWithoutValidation("If-Match",u.Etag);
        c.DefaultRequestHeaders.Add("Idempotency-Key",Guid.NewGuid().ToString());Assert.Equal(HttpStatusCode.Conflict,(await c.PostAsJsonAsync($"/api/v1/admin/users/{u.Id}/status",new{isActive=false})).StatusCode);
    }
    [Fact] public async Task PasswordChangeRevokesSessionsAndPreservesStrongPolicy()
    {
        using var f=new ApiFixture();using var c=await f.Login();
        var weak=await c.PostAsJsonAsync("/api/v1/auth/change-password",new{currentPassword=f.DoctorPassword,newPassword="weak",confirmPassword="weak"});Assert.Equal(HttpStatusCode.BadRequest,weak.StatusCode);
        var p=ApiFixture.Secret();Assert.Equal(HttpStatusCode.NoContent,(await c.PostAsJsonAsync("/api/v1/auth/change-password",new{currentPassword=f.DoctorPassword,newPassword=p,confirmPassword=p})).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await c.GetAsync("/api/v1/auth/me")).StatusCode);
        Assert.False(f.Store.Read(t=>t.All<User>(StoreTransaction.Identity).Single(u=>u.Role=="Orthodontist")).DemoCredential);
    }
    [Fact] public void InitializationIsIdempotentAndNeverOverwritesHashes()
    {
        using var f=new ApiFixture();var before=f.Store.Read(t=>t.All<User>(StoreTransaction.Identity));Assert.False(f.Identity.Initialize(ApiFixture.Secret(),ApiFixture.Secret(),"x","y",true));
        var after=f.Store.Read(t=>t.All<User>(StoreTransaction.Identity));Assert.Equal(2,after.Count);Assert.Equal(before.Select(u=>u.PasswordHash),after.Select(u=>u.PasswordHash));Assert.All(after,u=>Assert.DoesNotContain(f.DoctorPassword,u.PasswordHash));
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SessionLastsOneWeekWithOrWithoutActivityAndExpiresAtDeadline(bool active)
    {
        using var f=new ApiFixture();using var c=await f.Login();var expiresAt=f.Clock.Now.AddDays(7);
        if(active)
        {
            for(var day=1;day<7;day++)
            {
                f.Clock.Now=f.Clock.Now.AddDays(1);
                var me=await c.GetFromJsonAsync<JsonElement>("/api/v1/auth/me");Assert.Equal(expiresAt,me.GetProperty("sessionExpiresAt").GetDateTimeOffset());
            }
        }
        f.Clock.Now=expiresAt.AddSeconds(-1);Assert.Equal(HttpStatusCode.OK,(await c.GetAsync("/api/v1/auth/me")).StatusCode);
        f.Clock.Now=expiresAt;Assert.Equal(HttpStatusCode.Unauthorized,(await c.GetAsync("/api/v1/auth/me")).StatusCode);
    }
    [Fact] public void AccountLockoutGenericErrorsAndPersistentNetworkRateLimit()
    {
        using var f=new ApiFixture();for(var i=0;i<5;i++)Assert.Equal(401,Assert.Throws<DomainException>(()=>f.Identity.Login("gözler",ApiFixture.Secret(),"local-test")).Status);
        Assert.Equal(401,Assert.Throws<DomainException>(()=>f.Identity.Login("gözler",f.DoctorPassword,"local-test")).Status);
        for(var i=0;i<4;i++)Assert.Equal(401,Assert.Throws<DomainException>(()=>f.Identity.Login("unknown",ApiFixture.Secret(),"local-test")).Status);
        var restarted=new IdentityService(new LocalStore(Path.Combine(f.DirectoryPath,"tooth-fairy.db")),f.Clock);
        Assert.Equal(429,Assert.Throws<DomainException>(()=>restarted.Login("unknown",ApiFixture.Secret(),"local-test")).Status);
        f.Clock.Now=f.Clock.Now.AddMinutes(16);Assert.NotEmpty(f.Identity.Login("gözler",f.DoctorPassword,"local-test").Handle);
    }
}
