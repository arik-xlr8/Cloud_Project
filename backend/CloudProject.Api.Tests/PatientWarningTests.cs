using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ToothFairy;
using Xunit;

public static class ClinicalTest
{
    public static async Task<JsonElement> Send(HttpClient client,string method,string path,object body,string? etag=null,string? key=null)
    {
        using var request=new HttpRequestMessage(new HttpMethod(method),"/api/v1"+path){Content=JsonContent.Create(body)};request.Headers.Add("Idempotency-Key",key??Guid.NewGuid().ToString());if(etag!=null)request.Headers.TryAddWithoutValidation("If-Match",etag);
        var response=await client.SendAsync(request);response.EnsureSuccessStatusCode();return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
    public static async Task Initialize(HttpClient c)=>await Send(c,"POST","/preferences/initialize",new{});
    public static object PatientBody(string name="Demo Hasta 001")=>new{displayName=name,treatmentStartDate="2026-01-01",treatmentCategoryId="category:treatment:0",treatmentStatus="active",clinicalNotes="Sentetik test kaydı",contact=(object?)null};
    public static async Task<JsonElement> Patient(HttpClient c,string name="Demo Hasta 001")=>await Send(c,"POST","/patients",PatientBody(name));
    public static string Id(JsonElement e)=>e.GetProperty("id").GetString()!;
    public static string Etag(JsonElement e)=>e.GetProperty("etag").GetString()!;
}
public sealed class PatientWarningTests
{
    [Fact] public async Task PatientCreateEditAndStalePreconditions()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=await ClinicalTest.Patient(c);
        var changed=await ClinicalTest.Send(c,"PUT",$"/patients/{ClinicalTest.Id(p)}",ClinicalTest.PatientBody("Demo Hasta Yeni"),ClinicalTest.Etag(p));Assert.Equal("Demo Hasta Yeni",changed.GetProperty("displayName").GetString());
        using var stale=new HttpRequestMessage(HttpMethod.Put,$"/api/v1/patients/{ClinicalTest.Id(p)}"){Content=JsonContent.Create(ClinicalTest.PatientBody())};stale.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());stale.Headers.TryAddWithoutValidation("If-Match",ClinicalTest.Etag(p));Assert.Equal(HttpStatusCode.PreconditionFailed,(await c.SendAsync(stale)).StatusCode);
    }
    [Fact] public async Task ThreeWarningsWithdrawOnePreservesHistoryAndReplaysSafely()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=await ClinicalTest.Patient(c);var path=$"/patients/{ClinicalTest.Id(p)}/warnings";JsonElement last=default;
        for(var i=1;i<=3;i++){last=await ClinicalTest.Send(c,"POST",path,new{category="poorOralHygiene",note="Sentetik açıklama"});Assert.Equal(i,last.GetProperty("activeWarningCount").GetInt32());}
        var w=last.GetProperty("warning");var key=Guid.NewGuid().ToString();var withdrawal=$"{path}/{ClinicalTest.Id(w)}/withdraw";
        var r=await ClinicalTest.Send(c,"POST",withdrawal,new{reason="Sentetik düzeltme"},ClinicalTest.Etag(w),key);var replay=await ClinicalTest.Send(c,"POST",withdrawal,new{reason="Sentetik düzeltme"},ClinicalTest.Etag(w),key);
        Assert.Equal(2,r.GetProperty("activeWarningCount").GetInt32());Assert.Equal(2,replay.GetProperty("activeWarningCount").GetInt32());Assert.Equal("Sentetik düzeltme",r.GetProperty("warning").GetProperty("withdrawalReason").GetString());
        var history=await c.GetFromJsonAsync<JsonElement>("/api/v1"+path);Assert.Equal(3,history.GetProperty("items").GetArrayLength());Assert.Single(history.GetProperty("items").EnumerateArray(),e=>e.GetProperty("status").GetString()=="withdrawn");
    }
    [Fact] public async Task WarningHistoryPagesGlobalSortingAndRestartCounts()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var a=await ClinicalTest.Patient(c,"Demo A");var b=await ClinicalTest.Patient(c,"Demo B");
        for(var i=0;i<28;i++)await ClinicalTest.Send(c,"POST",$"/patients/{ClinicalTest.Id(b)}/warnings",new{category="other",customReason="Sentetik neden"});
        var list=await c.GetFromJsonAsync<JsonElement>("/api/v1/patients?sort=activeWarningCount&direction=desc&pageSize=1");Assert.Equal(ClinicalTest.Id(b),ClinicalTest.Id(list.GetProperty("items")[0]));Assert.Equal(28,list.GetProperty("items")[0].GetProperty("activeWarningCount").GetInt32());
        var h=await c.GetFromJsonAsync<JsonElement>($"/api/v1/patients/{ClinicalTest.Id(b)}/warnings");Assert.Equal(25,h.GetProperty("items").GetArrayLength());var cursor=Uri.EscapeDataString(h.GetProperty("nextCursor").GetString()!);var h2=await c.GetFromJsonAsync<JsonElement>($"/api/v1/patients/{ClinicalTest.Id(b)}/warnings?cursor={cursor}");Assert.Equal(3,h2.GetProperty("items").GetArrayLength());
        var owner=f.Store.Read(t=>t.All<User>(StoreTransaction.Identity).Single(u=>u.Role=="Orthodontist").Id);var restarted=new LocalStore(Path.Combine(f.DirectoryPath,"tooth-fairy.db"));Assert.Equal(28,restarted.Read(t=>t.WarningCounts(owner)[ClinicalTest.Id(b)]));
        var zero=await c.GetFromJsonAsync<JsonElement>("/api/v1/patients?warningFilter=withoutWarnings");Assert.Equal(ClinicalTest.Id(a),ClinicalTest.Id(zero.GetProperty("items")[0]));
    }
    [Fact] public async Task ArchiveBlocksNewWarningsButAllowsWithdrawAndRestore()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=await ClinicalTest.Patient(c);var id=ClinicalTest.Id(p);var warning=(await ClinicalTest.Send(c,"POST",$"/patients/{id}/warnings",new{category="missedAppointment"})).GetProperty("warning");
        var archived=await ClinicalTest.Send(c,"POST",$"/patients/{id}/archive",new{},ClinicalTest.Etag(p));
        using var req=new HttpRequestMessage(HttpMethod.Post,$"/api/v1/patients/{id}/warnings"){Content=JsonContent.Create(new{category="other"})};req.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());Assert.Equal(HttpStatusCode.Conflict,(await c.SendAsync(req)).StatusCode);
        var withdrawn=await ClinicalTest.Send(c,"POST",$"/patients/{id}/warnings/{ClinicalTest.Id(warning)}/withdraw",new{},ClinicalTest.Etag(warning));Assert.Equal(0,withdrawn.GetProperty("activeWarningCount").GetInt32());
        await ClinicalTest.Send(c,"POST",$"/patients/{id}/restore",new{},ClinicalTest.Etag(archived));
        Assert.Equal(1,(await ClinicalTest.Send(c,"POST",$"/patients/{id}/warnings",new{category="other"})).GetProperty("activeWarningCount").GetInt32());
    }
    [Fact] public async Task ClinicalEndpointsRejectAdminAndForgedServerFields()
    {
        using var f=new ApiFixture();using var c=await f.Login();using var admin=await f.Login(true);await ClinicalTest.Initialize(c);var p=await ClinicalTest.Patient(c);
        foreach(var path in new[]{"/patients","/preferences","/categories",$"/patients/{ClinicalTest.Id(p)}/warnings"})Assert.Equal(HttpStatusCode.Forbidden,(await admin.GetAsync("/api/v1"+path)).StatusCode);
        using var forged=new HttpRequestMessage(HttpMethod.Post,$"/api/v1/patients/{ClinicalTest.Id(p)}/warnings"){Content=JsonContent.Create(new{category="other",ownerKey="foreign",status="withdrawn"})};forged.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());Assert.Equal(HttpStatusCode.BadRequest,(await c.SendAsync(forged)).StatusCode);
    }
    [Fact] public async Task CategoriesInitializeIdempotentlyAndRetainStableIds()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);await ClinicalTest.Initialize(c);var cats=await c.GetFromJsonAsync<JsonElement>("/api/v1/categories?pageSize=100");Assert.Equal(19,cats.GetProperty("items").GetArrayLength());
        var cat=await ClinicalTest.Send(c,"POST","/categories",new{kind="procedure",name="Sentetik işlem"});var renamed=await ClinicalTest.Send(c,"PUT",$"/categories/{ClinicalTest.Id(cat)}",new{name="Yeni sentetik işlem"},ClinicalTest.Etag(cat));Assert.Equal(ClinicalTest.Id(cat),ClinicalTest.Id(renamed));
    }
    [Fact] public async Task TurkishSearchAndChangedCountCursor()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=await ClinicalTest.Patient(c,"IŞIK Demo");await ClinicalTest.Patient(c,"İREM Demo");
        var search=await c.GetFromJsonAsync<JsonElement>("/api/v1/patients?search="+Uri.EscapeDataString("ış"));Assert.Single(search.GetProperty("items").EnumerateArray());
        var list=await c.GetFromJsonAsync<JsonElement>("/api/v1/patients?pageSize=1");await ClinicalTest.Send(c,"POST",$"/patients/{ClinicalTest.Id(p)}/warnings",new{category="other"});
        Assert.Equal(HttpStatusCode.Conflict,(await c.GetAsync("/api/v1/patients?pageSize=1&cursor="+Uri.EscapeDataString(list.GetProperty("nextCursor").GetString()!))).StatusCode);
    }
}
