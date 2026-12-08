using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace ToothFairy;

public sealed record SafeUser(string Id, string Username, string DisplayName, string Role, bool IsActive, bool MustChangePassword, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string Etag);
public sealed record Actor(User User, AppSession Session);
public sealed record LoginResult(string Handle, Actor Actor);
public interface IExternalIdentityProvider { bool IsConfigured { get; } }
public sealed class UnconfiguredEntraProvider : IExternalIdentityProvider { public bool IsConfigured => false; }

public sealed partial class IdentityService(IDocumentStore store, TimeProvider clock,CloudOptions? cloud=null)
{
    public const string CookieName = "__Host-ToothFairySession";
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(7);
    private const string DirectoryKey = StoreTransaction.Identity;
    private readonly PasswordHasher<User> hasher = new();
    private static readonly User DummyUser = new();
    private static readonly string DummyHash = new PasswordHasher<User>().HashPassword(DummyUser, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
    public static SafeUser Summary(User u) => new(u.Id,u.Username,u.DisplayName,u.Role,u.IsActive,u.MustChangePassword,u.CreatedAt,u.UpdatedAt,u.Etag);
    public static string Hash(string input) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));
    public static void PasswordPolicy(string password, string confirmation, string username)
    {
        Rules.Require(password == confirmation, "password_mismatch", "Şifreler eşleşmiyor.");
        Rules.Require(password.Length is >= 12 and <= 128 && password.Any(char.IsUpper) && password.Any(char.IsLower) && password.Any(char.IsDigit) && password.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c)) && !Rules.Normalize(password).Contains(Rules.Normalize(username),StringComparison.Ordinal), "weak_password", "Şifre 12–128 karakter, büyük/küçük harf, rakam ve simge içermeli; kullanıcı adını içermemelidir.");
    }
    public bool Initialize(string orthodontistPassword, string administratorPassword, string orthodontistName, string administratorName, bool development)
    {
        Rules.Require(development, "local_only", "Başlatma yalnızca yerel geliştirme ortamında kullanılabilir.",403);
        Rules.Require(orthodontistPassword.Length is >= 1 and <= 128 && administratorPassword.Length is >= 1 and <= 128);
        return store.Write(t =>
        {
            if(t.All<User>(DirectoryKey).Count != 0) return false;
            foreach(var (username,password,name,role) in new[]{("gözler",orthodontistPassword,orthodontistName,"Orthodontist"),("arık",administratorPassword,administratorName,"Administrator")})
            {
                var user = new User { Username=username,NormalizedUsername=Rules.Username(username),DisplayName=Rules.Text(name,1,100,"Görünen ad"),Role=role,DemoCredential=true };
                user.PasswordHash=hasher.HashPassword(user,password); t.Put(DirectoryKey,user,clock.GetUtcNow());
                Audit(t,null,user.Id,"initialize");
            }
            return true;
        });
    }
    private void Audit(IStoreTransaction t,string? actor,string? target,string action,string outcome="success") => t.Put(DirectoryKey,new SecurityAudit {ActorId=actor,TargetId=target,Action=action,Outcome=outcome},clock.GetUtcNow());
    public LoginResult Login(string username,string password,string networkKey)
    {
        Rules.Require(password.Length <=128 && username.Length <=128,"login_failed","Kullanıcı adı veya şifre hatalı ya da hesap kullanılamıyor.",401);
        var now=clock.GetUtcNow();
        var result=store.Write(t =>
        {
            t.DeleteExpired<RateBucket>(DirectoryKey,b=>b.ExpiresAt<=now);
            foreach(var (seconds,limit) in new[]{(60,10),(3600,100)})
            {
                var bucketId=Hash($"{networkKey}:{seconds}:{now.ToUnixTimeSeconds()/seconds}");
                var bucket=t.Get<RateBucket>(DirectoryKey,bucketId)??new RateBucket{Id=bucketId,ExpiresAt=now.AddSeconds(seconds)};
                if(bucket.Count>=limit) return (LoginResult?)null;
            }
            foreach(var seconds in new[]{60,3600})
            {
                var id=Hash($"{networkKey}:{seconds}:{now.ToUnixTimeSeconds()/seconds}");
                var bucket=t.Get<RateBucket>(DirectoryKey,id)??new RateBucket{Id=id,ExpiresAt=now.AddSeconds(seconds)};
                bucket.Count++;t.Put(DirectoryKey,bucket,now);
            }
            var canonical=Rules.Normalize(username);
            var user=t.FindUser(canonical);
            var verified=hasher.VerifyHashedPassword(user??DummyUser,user?.PasswordHash??DummyHash,password);
            if(user==null||verified==PasswordVerificationResult.Failed||!user.IsActive||user.LockoutEndAt>now||user.TemporaryPasswordExpiresAt<=now||(cloud?.Enabled==true&&user.DemoCredential))
            {
                if(user!=null && user.LockoutEndAt<=now) {user.LockoutEndAt=null;user.FailedLocalAttempts=0;}
                if(user!=null && !(user.LockoutEndAt>now))
                { user.FailedLocalAttempts++;if(user.FailedLocalAttempts>=5)user.LockoutEndAt=now.AddMinutes(15);t.Put(DirectoryKey,user,now); }
                Audit(t,null,user?.Id,"login","denied");
                return new LoginResult("",new Actor(new User(),new AppSession()));
            }
            user.FailedLocalAttempts=0;user.LockoutEndAt=null;
            if(verified==PasswordVerificationResult.SuccessRehashNeeded)user.PasswordHash=hasher.HashPassword(user,password);
            t.Put(DirectoryKey,user,now);
            var handle=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var session=new AppSession {Id=Hash(handle),UserId=user.Id,UserSecurityVersion=user.SecurityVersion,IdleExpiresAt=now.Add(SessionLifetime),AbsoluteExpiresAt=now.Add(SessionLifetime),RecentLocalProofAt=now};
            t.Put(DirectoryKey,session,now);Audit(t,user.Id,user.Id,"login");
            return new LoginResult(handle,new Actor(user,session));
        });
        if(result==null)throw new DomainException(429,"rate_limited","Çok fazla deneme yapıldı. Lütfen daha sonra yeniden deneyin.");
        Rules.Require(result.Handle.Length>0,"login_failed","Kullanıcı adı veya şifre hatalı ya da hesap kullanılamıyor.",401);
        return result;
    }
    public Actor Authenticate(string? handle,bool bearer=false)
    {
        Rules.Require(handle?.Length==64,"unauthorized","Oturum açın.",401);
        return store.Write(t=>
        {
            var now=clock.GetUtcNow();var s=t.Get<AppSession>(DirectoryKey,Hash(handle!));
            var u=s==null?null:t.Get<User>(DirectoryKey,s.UserId);
            Rules.Require(s!=null&&u!=null&&u.IsActive&&!s.Revoked&&s.UserSecurityVersion==u.SecurityVersion&&s.IdleExpiresAt>now&&s.AbsoluteExpiresAt>now&&!(u.TemporaryPasswordExpiresAt<=now),"unauthorized","Oturumunuz sona erdi. Yeniden giriş yapın.",401);
            Rules.Require(!(cloud?.Enabled==true&&u!.DemoCredential)&&s!.Transport==(bearer?"bearer":"cookie")&&(!bearer||s.AccessExpiresAt>now),"unauthorized","Oturumunuz sona erdi. Yeniden giriş yapın.",401);
            if(s!.FamilyId!=null)Rules.Require(t.Get<SessionFamily>(DirectoryKey,s.FamilyId) is {Revoked:false},"unauthorized","Oturumunuz sona erdi. Yeniden giriş yapın.",401);
            s!.IdleExpiresAt=new[]{now.Add(SessionLifetime),s.AbsoluteExpiresAt}.Min();t.Put(DirectoryKey,s,now);
            return new Actor(u!,s);
        });
    }
    public void Logout(Actor actor) => store.Write(t=>{var session=t.Get<AppSession>(DirectoryKey,actor.Session.Id);if(session!=null){session.Revoked=true;t.Put(DirectoryKey,session,clock.GetUtcNow());if(session.FamilyId!=null){var family=t.Need<SessionFamily>(DirectoryKey,session.FamilyId);family.Revoked=true;t.Put(DirectoryKey,family,clock.GetUtcNow());}}Audit(t,actor.User.Id,actor.User.Id,"logout");return 0;});
    private void VerifyCurrent(Actor actor,string password,int status=401)
    {
        Rules.Require(password.Length<=128,"invalid_password","Şifre doğrulanamadı.",status);
        var valid=store.Write(t=>
        {
            var now=clock.GetUtcNow();var u=t.Need<User>(DirectoryKey,actor.User.Id);
            if(u.LockoutEndAt>now)return false;
            if(u.LockoutEndAt<=now){u.LockoutEndAt=null;u.FailedLocalAttempts=0;}
            var accepted=hasher.VerifyHashedPassword(u,u.PasswordHash,password)!=PasswordVerificationResult.Failed;
            if(accepted)u.FailedLocalAttempts=0;
            else {u.FailedLocalAttempts++;if(u.FailedLocalAttempts>=5){u.LockoutEndAt=now.AddMinutes(15);u.SecurityVersion++;u.EntraValidAfter=now;}Audit(t,u.Id,u.Id,"password_proof","denied");}
            t.Put(DirectoryKey,u,now);return accepted;
        });
        Rules.Require(valid,"invalid_password","Şifre doğrulanamadı.",status);
    }
    public void Reauthenticate(Actor actor,string password)
    {
        VerifyCurrent(actor,password);
        store.Write(t=>{var s=t.Need<AppSession>(DirectoryKey,actor.Session.Id);s.RecentLocalProofAt=clock.GetUtcNow();t.Put(DirectoryKey,s,clock.GetUtcNow());return 0;});
    }
    public void ChangePassword(Actor actor,string current,string password,string confirmation) { VerifyCurrent(actor,current,400); store.Write(t=>
    {
        var user=t.Need<User>(DirectoryKey,actor.User.Id);
        
        PasswordPolicy(password,confirmation,user.Username);Rules.Require(current!=password,"same_password","Yeni şifre farklı olmalıdır.");
        user.PasswordHash=hasher.HashPassword(user,password);user.MustChangePassword=false;user.DemoCredential=false;user.TemporaryPasswordExpiresAt=null;user.SecurityVersion++;user.EntraValidAfter=clock.GetUtcNow();
        user.FailedLocalAttempts=0;user.LockoutEndAt=null;t.Put(DirectoryKey,user,clock.GetUtcNow());Audit(t,user.Id,user.Id,"password_changed");return 0;
    });
    }
    public void RecentProof(Actor actor) => Rules.Require(actor.Session.RecentLocalProofAt>=clock.GetUtcNow().AddMinutes(-5),"reauthentication_required","Bu işlem için şifrenizi yeniden doğrulayın.",403);
    public SafeUser Create(Actor actor,string username,string name,string password,string confirmation,bool active)
    {
        RecentProof(actor);var canonical=Rules.Username(username);PasswordPolicy(password,confirmation,username);
        return store.Write(t=>
        {
            var user=new User{Username=username.Normalize().Trim(),NormalizedUsername=canonical,DisplayName=Rules.Text(name,1,100,"Görünen ad"),IsActive=active,MustChangePassword=true,TemporaryPasswordExpiresAt=clock.GetUtcNow().AddHours(24)};
            user.PasswordHash=hasher.HashPassword(user,password);t.Put(DirectoryKey,user,clock.GetUtcNow());t.Advance(DirectoryKey,clock.GetUtcNow());Audit(t,actor.User.Id,user.Id,"user_created");return Summary(user);
        });
    }
    public SafeUser Edit(Actor actor,string id,string etag,string username,string name,string? key=null) => ChangeUser(actor,id,etag,"user_edited",u=>{u.Username=username.Normalize().Trim();u.NormalizedUsername=Rules.Username(username);u.DisplayName=Rules.Text(name,1,100,"Görünen ad");},key,new{username,name});
    public SafeUser Reset(Actor actor,string id,string etag,string password,string confirmation) => ChangeUser(actor,id,etag,"password_reset",u=>
    {
        Rules.Require(u.Role=="Orthodontist","forbidden","Bu işlem kullanılamıyor.",403);PasswordPolicy(password,confirmation,u.Username);
        u.PasswordHash=hasher.HashPassword(u,password);u.MustChangePassword=true;u.TemporaryPasswordExpiresAt=clock.GetUtcNow().AddHours(24);u.SecurityVersion++;u.EntraValidAfter=clock.GetUtcNow();u.FailedLocalAttempts=0;u.LockoutEndAt=null;
    });
    public SafeUser SetActive(Actor actor,string id,string etag,bool active,string? key=null) => ChangeUser(actor,id,etag,"status_changed",u=>
    {
        if(!active&&u.Role=="Administrator")Rules.Require(store.Read(t=>t.All<User>(DirectoryKey).Count(x=>x.Role=="Administrator"&&x.IsActive))>1,"last_administrator","Son aktif yönetici devre dışı bırakılamaz.",409);
        if(u.IsActive!=active){u.IsActive=active;u.SecurityVersion++;u.EntraValidAfter=clock.GetUtcNow();}
    },key,new{active});
    public void AuditDenied(Actor actor) => store.Write(t=>{Audit(t,actor.User.Id,null,"admin_mutation","denied");return 0;});
    private SafeUser ChangeUser(Actor actor,string id,string etag,string action,Action<User> change,string? key=null,object? payload=null)
    {
        RecentProof(actor);
        return store.Write(t=>
        {
            var user=t.Need<User>(DirectoryKey,id);Rules.Require(user.Role=="Orthodontist"||user.Id==actor.User.Id,"forbidden","Bu işlem kullanılamıyor.",403);
            var receiptId=key==null?null:Hash($"{actor.User.Id}:{action}:{id}:{key}");
            var requestHash=Hash(System.Text.Json.JsonSerializer.Serialize(payload));
            if(receiptId!=null)
            {
                Rules.Require(Guid.TryParse(key,out _),"idempotency_required","İşlem anahtarı gerekli.");
                var previous=t.Get<CommandReceipt>(DirectoryKey,receiptId);
                if(previous?.ExpiresAt>clock.GetUtcNow()){Rules.Require(previous.RequestHash==requestHash,"idempotency_conflict","Bu işlem anahtarı başka bir içerikle kullanıldı.",409);return Summary(user);}
            }
            Rules.Match(user,etag);change(user);t.Put(DirectoryKey,user,clock.GetUtcNow());t.Advance(DirectoryKey,clock.GetUtcNow());Audit(t,actor.User.Id,id,action);
            if(receiptId!=null)t.Put(DirectoryKey,new CommandReceipt{Id=receiptId,RequestHash=requestHash,ResourceId=id,ExpiresAt=clock.GetUtcNow().AddHours(24)},clock.GetUtcNow());
            return Summary(user);
        });
    }
}
