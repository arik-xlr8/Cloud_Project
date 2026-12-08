namespace ToothFairy;
public sealed partial class IdentityService
{
    // Called only by the future approved operator tool, never exposed as HTTP.
    public void InitializeProductionAdministrator(string username,string displayName,string password,string confirmation)
    {
        Rules.Require(cloud?.Enabled==true,"cloud_only","Cloud configuration required.",403);
        var normalized=Rules.Username(username);PasswordPolicy(password,confirmation,username);
        var name=Rules.Text(displayName,1,100,"Display name");
        store.Write(t=>{Rules.Require(t.All<User>(DirectoryKey).Count==0,"already_initialized","Identity directory is not empty.",409);
            var user=new User{Username=username.Normalize().Trim(),NormalizedUsername=normalized,DisplayName=name,Role="Administrator",DemoCredential=false};
            user.PasswordHash=hasher.HashPassword(user,password);t.Put(DirectoryKey,user,clock.GetUtcNow());Audit(t,null,user.Id,"production_initialize");return 0;});
    }
}
