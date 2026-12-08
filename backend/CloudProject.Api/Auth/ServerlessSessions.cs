using System.Security.Cryptography;

namespace ToothFairy;

public sealed record BearerGrant(string AccessToken,string RefreshToken,DateTimeOffset AccessExpiresAt,Actor Actor);

public sealed partial class IdentityService
{
    public static readonly TimeSpan AccessLifetime=TimeSpan.FromMinutes(5);
    public BearerGrant MakeBearer(LoginResult login)=>store.Write(t=>
    {
        var session=t.Need<AppSession>(DirectoryKey,login.Actor.Session.Id);session.Transport="bearer";
        session.AccessExpiresAt=clock.GetUtcNow().Add(AccessLifetime);session.FamilyId=Guid.NewGuid().ToString("N");
        t.Put(DirectoryKey,new SessionFamily{Id=session.FamilyId},clock.GetUtcNow());t.Put(DirectoryKey,session,clock.GetUtcNow());
        var refresh=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        t.Put(DirectoryKey,new RefreshGrant{Id=Hash(refresh),SessionId=session.Id,FamilyId=session.FamilyId,ExpiresAt=session.AbsoluteExpiresAt},clock.GetUtcNow());
        return new BearerGrant(login.Handle,refresh,session.AccessExpiresAt.Value,new Actor(login.Actor.User,session));
    });
    public BearerGrant RefreshBearer(string refresh,ExternalIdentity? external=null)
    {
        Rules.Require(refresh.Length==64,"unauthorized","Yeniden giriş yapın.",401);
        var result=store.Write(t=>
        {
            var now=clock.GetUtcNow();var grant=t.Get<RefreshGrant>(DirectoryKey,Hash(refresh));
            if(grant==null||grant.ExpiresAt<=now)return null;
            var family=t.Get<SessionFamily>(DirectoryKey,grant.FamilyId);
            if(family==null||family.Revoked)return null;
            if(grant.Used){family.Revoked=true;t.Put(DirectoryKey,family,now);return null;}
            var old=t.Get<AppSession>(DirectoryKey,grant.SessionId);var user=old==null?null:t.Get<User>(DirectoryKey,old.UserId);
            if(old==null||user==null||!user.IsActive||old.Revoked||old.UserSecurityVersion!=user.SecurityVersion||old.AbsoluteExpiresAt<=now||old.IdleExpiresAt<=now||user.TemporaryPasswordExpiresAt<=now||(cloud?.Enabled==true&&user.DemoCredential))return null;
            if(old.AuthMethod=="entra"&&(external==null||external.IssuedAt<=user.EntraValidAfter||old.EntraSubject!=external.Key||t.Get<ExternalIdentityLink>(DirectoryKey,external.Key)?.UserId!=user.Id))return null;
            grant.Used=true;t.Put(DirectoryKey,grant,now);old.Revoked=true;t.Put(DirectoryKey,old,now);
            var handle=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));var renewal=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var session=new AppSession{Id=Hash(handle),UserId=user.Id,UserSecurityVersion=user.SecurityVersion,Transport="bearer",AuthMethod=old.AuthMethod,EntraSubject=old.EntraSubject,
                FamilyId=old.FamilyId,AbsoluteExpiresAt=old.AbsoluteExpiresAt,IdleExpiresAt=new[]{now.Add(SessionLifetime),old.AbsoluteExpiresAt}.Min(),AccessExpiresAt=new[]{now.Add(AccessLifetime),old.AbsoluteExpiresAt}.Min(),RecentLocalProofAt=old.RecentLocalProofAt};
            t.Put(DirectoryKey,session,now);t.Put(DirectoryKey,new RefreshGrant{Id=Hash(renewal),SessionId=session.Id,FamilyId=session.FamilyId!,ExpiresAt=session.AbsoluteExpiresAt},now);
            return new BearerGrant(handle,renewal,session.AccessExpiresAt.Value,new Actor(user,session));
        });
        return result??throw new DomainException(401,"unauthorized","Oturumunuz sona erdi. Yeniden giriş yapın.");
    }
    public void LinkExternal(Actor actor,ExternalIdentity external)
    {
        RecentProof(actor);
        store.Write(t=>{var existing=t.Get<ExternalIdentityLink>(DirectoryKey,external.Key);Rules.Require(existing==null||existing.UserId==actor.User.Id,"identity_already_linked","Bu Microsoft hesabı başka bir hesaba bağlı.",409);
            Rules.Require(!t.All<ExternalIdentityLink>(DirectoryKey).Any(link=>link.UserId==actor.User.Id&&link.Id!=external.Key),"identity_already_linked","Bu hesap zaten bir Microsoft hesabına bağlı.",409);
            t.Put(DirectoryKey,new ExternalIdentityLink{Id=external.Key,UserId=actor.User.Id},clock.GetUtcNow());Audit(t,actor.User.Id,actor.User.Id,"entra_linked");return 0;});
    }
    public LoginResult ExternalLogin(ExternalIdentity external)=>store.Write(t=>
    {
        var link=t.Get<ExternalIdentityLink>(DirectoryKey,external.Key);var user=link==null?null:t.Get<User>(DirectoryKey,link.UserId);var now=clock.GetUtcNow();
        Rules.Require(user!=null&&user.IsActive&&!user.MustChangePassword&&!user.DemoCredential&&!(user.TemporaryPasswordExpiresAt<=now),"identity_not_linked","Önce yerel hesabınızla giriş yapıp Microsoft hesabınızı bağlayın.",403);
        Rules.Require(external.IssuedAt>user!.EntraValidAfter,"fresh_microsoft_login_required","Microsoft hesabınızla yeniden giriş yapın.",401);
        var handle=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));var session=new AppSession{Id=Hash(handle),UserId=user!.Id,UserSecurityVersion=user.SecurityVersion,AuthMethod="entra",EntraSubject=external.Key,IdleExpiresAt=now.Add(SessionLifetime),AbsoluteExpiresAt=now.Add(SessionLifetime)};
        t.Put(DirectoryKey,session,now);Audit(t,user.Id,user.Id,"entra_login");return new LoginResult(handle,new Actor(user,session));
    });
    public void ValidateExternalBinding(Actor actor,ExternalIdentity external)
    {
        Rules.Require(actor.Session.AuthMethod=="entra"&&actor.Session.EntraSubject==external.Key,"invalid_bearer","Microsoft oturumu eşleşmiyor.",401);
        Rules.Require(external.IssuedAt>actor.User.EntraValidAfter,"invalid_bearer","Microsoft hesabınızla yeniden giriş yapın.",401);
        Rules.Require(store.Read(t=>t.Get<ExternalIdentityLink>(DirectoryKey,external.Key)?.UserId)==actor.User.Id,"invalid_bearer","Microsoft oturumu eşleşmiyor.",401);
    }
}
