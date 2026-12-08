using Microsoft.AspNetCore.Antiforgery;

namespace ToothFairy;
public sealed record LoginInput(string Username,string Password);
public sealed record PasswordInput(string CurrentPassword,string NewPassword,string ConfirmPassword);
public sealed record ProofInput(string Password);
public sealed record UserInput(string Username,string DisplayName,string Password,string ConfirmPassword,bool IsActive=true);
public sealed record UserEditInput(string Username,string DisplayName);
public sealed record ResetInput(string TemporaryPassword,string ConfirmPassword);
public sealed record ActiveInput(bool IsActive);
public sealed record RefreshInput(string RefreshToken);
public sealed record LinkEntraInput(string AccessToken);

public static class AuthEndpoints
{
    public static Actor Actor(this HttpContext context) => (Actor)context.Items["actor"]!;
    public static string Owner(this HttpContext context) => context.Actor().User.Id;
    public static string Etag(this HttpContext context) => context.Request.Headers.IfMatch.ToString();
    private static object Me(Actor a,bool configured=false) => new {user=IdentityService.Summary(a.User),authMethod=a.Session.AuthMethod,sessionExpiresAt=a.Session.AbsoluteExpiresAt,entraConfigured=configured};
    private static object Bearer(BearerGrant grant,bool configured)=>new {user=IdentityService.Summary(grant.Actor.User),authMethod=grant.Actor.Session.AuthMethod,sessionExpiresAt=grant.Actor.Session.AbsoluteExpiresAt,entraConfigured=configured,grant.AccessToken,grant.RefreshToken,grant.AccessExpiresAt};
    private static IResult SignedIn(HttpContext c,IdentityService identity,LoginResult login,bool configured)
    {
        if(c.Items["bearerTransport"] is true)return Results.Ok(Bearer(identity.MakeBearer(login),configured));
        c.Response.Cookies.Append(IdentityService.CookieName,login.Handle,new CookieOptions{HttpOnly=true,Secure=true,SameSite=SameSiteMode.Lax,Path="/",MaxAge=IdentityService.SessionLifetime});
        return Results.Ok(Me(login.Actor,configured));
    }
    public static void MapIdentity(this WebApplication app)
    {
        var auth=app.MapGroup("/api/v1/auth");
        auth.MapGet("/csrf",(HttpContext c,IAntiforgery af)=>Results.Ok(new {token=c.Items["bearerTransport"] is true?"":af.GetAndStoreTokens(c).RequestToken}));
        auth.MapPost("/login",(LoginInput input,HttpContext c,IdentityService identity,IEntraTokenValidator entra)=>
        {
            var login=identity.Login(input.Username,input.Password,c.Connection.RemoteIpAddress?.ToString()??"test-host");
            return SignedIn(c,identity,login,entra.IsConfigured);
        });
        auth.MapGet("/me",(HttpContext c,IEntraTokenValidator entra)=>Results.Ok(Me(c.Actor(),entra.IsConfigured)));
        auth.MapPost("/refresh",async(RefreshInput input,HttpContext c,IdentityService identity,IEntraTokenValidator entra)=>{
            Rules.Require(c.Items["bearerTransport"] is true,"unauthorized","Yeniden giriş yapın.",401);
            var token=c.Request.Headers.Authorization.ToString();
            var external=token.StartsWith("Bearer ",StringComparison.Ordinal)?await entra.Validate(token[7..],c.RequestAborted):null;
            var grant=identity.RefreshBearer(input.RefreshToken,external);
            return Results.Ok(Bearer(grant,entra.IsConfigured));
        });
        auth.MapPost("/logout",(HttpContext c,IdentityService identity)=>{identity.Logout(c.Actor());c.Response.Cookies.Delete(IdentityService.CookieName,new CookieOptions{Secure=true,HttpOnly=true,SameSite=SameSiteMode.Lax,Path="/"});return Results.NoContent();});
        auth.MapPost("/change-password",(PasswordInput input,HttpContext c,IdentityService identity)=>{identity.ChangePassword(c.Actor(),input.CurrentPassword,input.NewPassword,input.ConfirmPassword);c.Response.Cookies.Delete(IdentityService.CookieName,new CookieOptions{Secure=true,Path="/"});return Results.NoContent();});
        auth.MapPost("/reauthenticate",(ProofInput input,HttpContext c,IdentityService identity)=>{identity.Reauthenticate(c.Actor(),input.Password);return Results.NoContent();});
        auth.MapPost("/entra/session",async(HttpContext c,IdentityService identity,IEntraTokenValidator entra)=>{
            var external=await entra.Validate(c.Request.Headers.Authorization.ToString().Replace("Bearer ","",StringComparison.Ordinal),c.RequestAborted);
            return SignedIn(c,identity,identity.ExternalLogin(external),entra.IsConfigured);
        });
        auth.MapPost("/link-entra",async(LinkEntraInput input,HttpContext c,IdentityService identity,IEntraTokenValidator entra)=>{identity.LinkExternal(c.Actor(),await entra.Validate(input.AccessToken,c.RequestAborted));return Results.NoContent();});
        var admin=app.MapGroup("/api/v1/admin");
        admin.MapGet("/dashboard",(IDocumentStore store,TimeProvider clock)=>store.Read(t=>{var all=t.All<User>(StoreTransaction.Identity);return new{totalUsers=all.Count,activeUsers=all.Count(u=>u.IsActive),inactiveUsers=all.Count(u=>!u.IsActive),generatedAt=clock.GetUtcNow()};}));
        admin.MapGet("/users",(HttpContext c,IDocumentStore store,ClinicalService clinical)=>store.Read(t=>
        {
            var query=c.Request.Query;var search=Rules.Normalize(query["search"].ToString());
            Rules.Require(query["isActive"].Count==0||query["isActive"] is var active&&active.ToString() is "true" or "false");
            var rows=t.All<User>(StoreTransaction.Identity).Where(u=>(u.NormalizedUsername.StartsWith(search,StringComparison.Ordinal)||Rules.Normalize(u.DisplayName).StartsWith(search,StringComparison.Ordinal))&&(query["isActive"].Count==0||u.IsActive==bool.Parse(query["isActive"]!))&&(query["role"].Count==0||u.Role==query["role"])).OrderBy(u=>u.NormalizedUsername).Select(IdentityService.Summary).ToList();
            return clinical.Page(c,t,rows,revisionOwner:StoreTransaction.Identity);
        }));
        admin.MapGet("/users/{id}",(string id,IDocumentStore store)=>store.Read(t=>IdentityService.Summary(t.Need<User>(StoreTransaction.Identity,id))));
        admin.MapPost("/users",(UserInput input,HttpContext c,IdentityService identity)=>{var u=identity.Create(c.Actor(),input.Username,input.DisplayName,input.Password,input.ConfirmPassword,input.IsActive);return Results.Created($"/api/v1/admin/users/{u.Id}",u);});
        admin.MapPut("/users/{id}",(string id,UserEditInput input,HttpContext c,IdentityService identity)=>identity.Edit(c.Actor(),id,c.Etag(),input.Username,input.DisplayName,c.Request.Headers["Idempotency-Key"].ToString()));
        admin.MapPost("/users/{id}/reset-password",(string id,ResetInput input,HttpContext c,IdentityService identity)=>{identity.Reset(c.Actor(),id,c.Etag(),input.TemporaryPassword,input.ConfirmPassword);return Results.NoContent();});
        admin.MapPost("/users/{id}/status",(string id,ActiveInput input,HttpContext c,IdentityService identity)=>identity.SetActive(c.Actor(),id,c.Etag(),input.IsActive,c.Request.Headers["Idempotency-Key"].ToString()));
    }
}
