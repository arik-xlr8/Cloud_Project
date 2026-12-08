using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ToothFairy;
using Xunit;

public sealed class TurkishUsernameTests
{
    [Theory]
    [InlineData("arık","ARIK")]
    [InlineData("gözler","GÖZLER")]
    [InlineData("çağrı","ÇAĞRI")]
    [InlineData("ışık","IŞIK")]
    [InlineData("şükrü","ŞÜKRÜ")]
    [InlineData("özge","ÖZGE")]
    public async Task Admin_http_create_edit_uniqueness_and_login_preserve_turkish_names(string username,string upper)
    {
        using var f=new ApiFixture();
        // Isolated synthetic fixture: free the requested names, including the two local seed names.
        f.Store.Write(t=>{foreach(var u in t.All<User>(StoreTransaction.Identity)){
            u.Username="seed."+u.Role.ToLowerInvariant();u.NormalizedUsername=Rules.Username(u.Username);t.Put(StoreTransaction.Identity,u,f.Clock.Now);}return 0;});
        using var admin=f.Client();await ApiFixture.Csrf(admin);
        (await admin.PostAsJsonAsync("/api/v1/auth/login",new{username="seed.administrator",password=f.AdminPassword})).EnsureSuccessStatusCode();
        await ApiFixture.Csrf(admin);
        var password=ApiFixture.Secret();
        var created=await admin.PostAsJsonAsync("/api/v1/admin/users",new{username,displayName="Synthetic Account",password,confirmPassword=password,isActive=true});
        created.EnsureSuccessStatusCode();var user=await created.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(username,user.GetProperty("username").GetString());Assert.Equal("Orthodontist",user.GetProperty("role").GetString());
        var duplicate=await admin.PostAsJsonAsync("/api/v1/admin/users",new{username=upper.Normalize(NormalizationForm.FormD),displayName="Duplicate",password,confirmPassword=password,isActive=true});
        Assert.Equal(HttpStatusCode.Conflict,duplicate.StatusCode);
        Assert.Equal("duplicate",(await duplicate.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
        admin.DefaultRequestHeaders.TryAddWithoutValidation("If-Match",user.GetProperty("etag").GetString());
        admin.DefaultRequestHeaders.Add("Idempotency-Key",Guid.NewGuid().ToString());
        var edited=await admin.PutAsJsonAsync("/api/v1/admin/users/"+user.GetProperty("id").GetString(),new{username=upper.Normalize(NormalizationForm.FormD),displayName="Synthetic Updated"});
        edited.EnsureSuccessStatusCode();
        using var login=f.Client();await ApiFixture.Csrf(login);
        var response=await login.PostAsJsonAsync("/api/v1/auth/login",new{username,password});response.EnsureSuccessStatusCode();
        var persisted=f.Store.Read(t=>t.FindUser(Rules.Username(username)));
        Assert.NotNull(persisted);Assert.Equal(username,persisted.NormalizedUsername);Assert.Equal(upper,persisted.Username);
    }

    [Theory]
    [InlineData("ar\0k")]
    [InlineData("ar\uFFFDk")]
    [InlineData("ar\u200Bk")]
    [InlineData("ar\u202Ek")]
    [InlineData("ar ık")]
    [InlineData("\"arık\"")]
    [InlineData("ar/ık")]
    [InlineData("ar\nk")]
    public void Corrupt_invisible_and_forbidden_input_is_rejected_without_repairing_it(string username)
        =>Assert.Equal("invalid_username",Assert.Throws<DomainException>(()=>Rules.Username(username)).Code);

    [Fact]
    public void Dotted_and_dotless_i_are_not_merged_or_transliterated()
    {
        Assert.Equal("arık",Rules.Username("ARIK"));Assert.Equal("arik",Rules.Username("ARİK"));
        Assert.NotEqual(Rules.Username("arık"),Rules.Username("arik"));
        Assert.Equal("ipek",Rules.Username("I\u0307PEK"));
    }
}
