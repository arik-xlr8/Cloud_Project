using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ToothFairy;
using Xunit;

public sealed class DashboardLegacyTests
{
    [Fact] public async Task RemovedQuotaRoutesAndRemindersDoNotExposeOrDeleteLegacyData()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);
        var owner=f.Store.Read(t=>t.All<User>(StoreTransaction.Identity).Single(u=>u.Role=="Orthodontist").Id);
        var legacy=new Quota{Name="Sentetik eski hedef",ProcedureCategoryId="category:procedure:1",TargetQuantity=3,StartDate="2026-12-01",Deadline="2026-12-09"};
        f.Store.Write(t=>{t.Put(owner,legacy,f.Clock.Now);t.Put(owner,new ReminderState{Id="legacy-reminder",ReadAt=f.Clock.Now},f.Clock.Now);return 0;});
        foreach(var path in new[]{"/quotas","/quotas/"+legacy.Id})Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync("/api/v1"+path)).StatusCode);
        using var post=new HttpRequestMessage(HttpMethod.Post,"/api/v1/quotas"){Content=JsonContent.Create(new{})};post.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.NotFound,(await c.SendAsync(post)).StatusCode);
        await ClinicalTest.Send(c,"POST","/reminders/refresh",new{});
        Assert.Empty((await c.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items").EnumerateArray());
        Assert.False((await c.GetFromJsonAsync<JsonElement>("/api/v1/dashboard")).TryGetProperty("quotaProgress",out _));
        var restarted=new LocalStore(Path.Combine(f.DirectoryPath,"tooth-fairy.db"));
        Assert.Equal(legacy.Name,restarted.Read(t=>t.Need<Quota>(owner,legacy.Id)).Name);
        Assert.NotNull(restarted.Read(t=>t.Need<ReminderState>(owner,"legacy-reminder")).ReadAt);
    }

    [Fact] public async Task DashboardCountsCurrentCompletedProceduresAndReversals()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);
        Assert.Equal(0,(await c.GetFromJsonAsync<JsonElement>("/api/v1/dashboard")).GetProperty("activePatientCount").GetInt32());
        var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));
        var p=await ProcedureReviewTests.Create(c,patient);
        p=await ClinicalTest.Send(c,"POST",$"/procedures/{ClinicalTest.Id(p)}/status",new{status="completed"},ClinicalTest.Etag(p));
        var dashboard=await c.GetFromJsonAsync<JsonElement>("/api/v1/dashboard");
        Assert.Equal(1,dashboard.GetProperty("activePatientCount").GetInt32());Assert.Equal(1,dashboard.GetProperty("completedProcedureCount").GetInt32());
        await ClinicalTest.Send(c,"POST",$"/procedures/{ClinicalTest.Id(p)}/status",new{status="cancelled"},ClinicalTest.Etag(p));
        Assert.Equal(0,(await c.GetFromJsonAsync<JsonElement>("/api/v1/dashboard")).GetProperty("completedProcedureCount").GetInt32());
    }
}
