using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ToothFairy;
using Xunit;

public sealed class SecurityMatrixTests
{
    private static async Task<HttpResponseMessage> Request(HttpClient c,string method,string path,object body,string? etag=null,string? key=null)
    {
        using var request=new HttpRequestMessage(new HttpMethod(method),"/api/v1"+path){Content=JsonContent.Create(body)};
        request.Headers.Add("Idempotency-Key",key??Guid.NewGuid().ToString());if(etag!=null)request.Headers.TryAddWithoutValidation("If-Match",etag);
        return await c.SendAsync(request);
    }
    [Theory]
    [InlineData("/patients","{}")]
    [InlineData("/patients","{\"displayName\":null}")]
    [InlineData("/appointments","{}")]
    [InlineData("/procedures","{}")]
    [InlineData("/categories","{}")]
    [InlineData("/patients/warning-counts/query","{\"patientIds\":null}")]
    public async Task MissingAndNullRequiredInputsAre400(string path,string json)
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);
        using var r=new HttpRequestMessage(HttpMethod.Post,"/api/v1"+path){Content=new StringContent(json,Encoding.UTF8,"application/json")};r.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());
        Assert.Equal(HttpStatusCode.BadRequest,(await c.SendAsync(r)).StatusCode);
    }
    [Fact] public async Task EveryClinicalFamilyIsIsolatedAndAdminForbidden()
    {
        using var f=new ApiFixture();using var c=await f.Login();using var admin=await f.Login(true);await ClinicalTest.Initialize(c);
        var patient=await ClinicalTest.Patient(c);var id=ClinicalTest.Id(patient);
        var warning=(await ClinicalTest.Send(c,"POST",$"/patients/{id}/warnings",new{category="other"})).GetProperty("warning");
        var appointment=await ClinicalTest.Send(c,"POST","/appointments",new{patientId=id,startAt=f.Clock.Now.AddHours(2).ToString("O"),durationMinutes=30,purpose="Sentetik kontrol",reminderOffsetsMinutes=new[]{60,1440}});
        var procedure=await ClinicalTest.Send(c,"POST","/procedures",ProcedureReviewTests.Body(id,ClinicalTest.Id(appointment)));
        procedure=await ClinicalTest.Send(c,"PUT",$"/procedures/{ClinicalTest.Id(procedure)}/review-request",new{pending=true},ClinicalTest.Etag(procedure));
        var cat=await ClinicalTest.Send(c,"POST","/categories",new{kind="treatment",name="Özel sentetik kategori"});
        await ClinicalTest.Send(c,"POST","/reminders/refresh",new{});
        var reminders=await c.GetFromJsonAsync<JsonElement>("/api/v1/reminders");var reminder=reminders.GetProperty("items")[0];
        var attachment=await(await AttachmentTests.Upload(c,id,AttachmentTests.SyntheticImage())).Content.ReadFromJsonAsync<JsonElement>();
        var initial=ApiFixture.Secret();var replacement=ApiFixture.Secret();var user=await ClinicalTest.Send(admin,"POST","/admin/users",new{username="second.doctor",displayName="İkinci Sentetik Ortodontist",password=initial,confirmPassword=initial});
        using var other=f.Client();await ApiFixture.Csrf(other);(await other.PostAsJsonAsync("/api/v1/auth/login",new{username="second.doctor",password=initial})).EnsureSuccessStatusCode();await ApiFixture.Csrf(other);
        Assert.Equal(HttpStatusCode.Forbidden,(await other.GetAsync("/api/v1/patients")).StatusCode);
        (await other.PostAsJsonAsync("/api/v1/auth/change-password",new{currentPassword=initial,newPassword=replacement,confirmPassword=replacement})).EnsureSuccessStatusCode();await ApiFixture.Csrf(other);
        (await other.PostAsJsonAsync("/api/v1/auth/login",new{username="second.doctor",password=replacement})).EnsureSuccessStatusCode();await ApiFixture.Csrf(other);await ClinicalTest.Initialize(other);
        foreach(var path in new[]{$"/patients/{id}",$"/patients/{id}/warnings",$"/patients/{id}/timeline",$"/patients/{id}/appointments",$"/patients/{id}/attachments",$"/appointments/{ClinicalTest.Id(appointment)}",$"/procedures/{ClinicalTest.Id(procedure)}",$"/procedures/{ClinicalTest.Id(procedure)}/history",$"/procedures/{ClinicalTest.Id(procedure)}/reviews",$"/attachments/{ClinicalTest.Id(attachment)}/content"})
        {Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync("/api/v1"+path)).StatusCode);Assert.Equal(HttpStatusCode.Forbidden,(await admin.GetAsync("/api/v1"+path)).StatusCode);}
        Assert.Equal(HttpStatusCode.NotFound,(await Request(other,"POST",$"/patients/{id}/warnings",new{category="other"})).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await Request(other,"POST",$"/patients/{id}/warnings/{ClinicalTest.Id(warning)}/withdraw",new{},ClinicalTest.Etag(warning))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await Request(other,"POST","/patients/warning-counts/query",new{patientIds=new[]{id}})).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await Request(other,"PUT",$"/categories/{ClinicalTest.Id(cat)}",new{name="Başka"},ClinicalTest.Etag(cat))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await Request(other,"PATCH",$"/reminders/{ClinicalTest.Id(reminder)}/state",new{isRead=true},ClinicalTest.Etag(reminder))).StatusCode);
        foreach(var path in new[]{"/patients","/procedures","/reviews/pending","/reminders","/preferences","/categories","/dashboard"})Assert.Equal(HttpStatusCode.Forbidden,(await admin.GetAsync("/api/v1"+path)).StatusCode);
        var empty=await other.GetFromJsonAsync<JsonElement>("/api/v1/dashboard");Assert.Equal(0,empty.GetProperty("activePatientCount").GetInt32());Assert.Equal(0,empty.GetProperty("pendingReviewCount").GetInt32());
        var populated=await c.GetFromJsonAsync<JsonElement>("/api/v1/dashboard");Assert.Single(populated.GetProperty("upcomingAppointments").EnumerateArray());Assert.Single(populated.GetProperty("pendingReviews").EnumerateArray());Assert.NotEmpty(populated.GetProperty("upcomingReminders").EnumerateArray());
        var me=await c.GetFromJsonAsync<JsonElement>("/api/v1/auth/me");var ownId=ClinicalTest.Id(me.GetProperty("user"));var directoryUser=await admin.GetFromJsonAsync<JsonElement>("/api/v1/admin/users/"+ownId);
        await ClinicalTest.Send(admin,"POST",$"/admin/users/{ownId}/status",new{isActive=false},ClinicalTest.Etag(directoryUser));
        Assert.Equal(HttpStatusCode.Unauthorized,(await c.GetAsync($"/api/v1/attachments/{ClinicalTest.Id(attachment)}/content")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await other.GetAsync("/api/v1/admin/users")).StatusCode);
        Assert.Equal("Orthodontist",user.GetProperty("role").GetString());
    }
    [Theory]
    [InlineData("missedAppointment")][InlineData("poorOralHygiene")][InlineData("elasticNonAdherence")][InlineData("alignerNonAdherence")][InlineData("bracketOrApplianceDamage")][InlineData("instructionNonAdherence")][InlineData("other")]
    public async Task AllWarningCategoriesRoundTrip(string category)
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var id=ClinicalTest.Id(await ClinicalTest.Patient(c));
        var r=await ClinicalTest.Send(c,"POST",$"/patients/{id}/warnings",new{category,customReason=category=="other"?"Sentetik neden":null,note="<script>sentetik</script>"});Assert.Equal(category,r.GetProperty("warning").GetProperty("category").GetString());Assert.Equal(1,r.GetProperty("activeWarningCount").GetInt32());
    }
    [Fact] public async Task ConcurrentWithdrawalsAndChangedReplayNeverDoubleApply()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=await ClinicalTest.Patient(c);var id=ClinicalTest.Id(p);var w=(await ClinicalTest.Send(c,"POST",$"/patients/{id}/warnings",new{category="other"})).GetProperty("warning");var path=$"/patients/{id}/warnings/{ClinicalTest.Id(w)}/withdraw";
        var key=Guid.NewGuid().ToString();var responses=await Task.WhenAll(Request(c,"POST",path,new{reason="Sentetik"},ClinicalTest.Etag(w),key),Request(c,"POST",path,new{reason="Sentetik"},ClinicalTest.Etag(w),key));Assert.All(responses,r=>Assert.Equal(HttpStatusCode.OK,r.StatusCode));
        Assert.Equal(HttpStatusCode.Conflict,(await Request(c,"POST",path,new{reason="Değişik"},ClinicalTest.Etag(w),key)).StatusCode);
        Assert.Equal(0,(await c.GetFromJsonAsync<JsonElement>("/api/v1/patients/"+id)).GetProperty("activeWarningCount").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest,(await Request(c,"POST",$"/patients/{id}/archive",new{ownerKey="forged"},ClinicalTest.Etag(p))).StatusCode);
        Assert.Equal((HttpStatusCode)428,(await Request(c,"POST",$"/patients/{id}/archive",new{})).StatusCode);
    }
    [Fact] public async Task CategoriesPreferencesAndCompletePagedHistory()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var prefs=await c.GetFromJsonAsync<JsonElement>("/api/v1/preferences");
        prefs=await ClinicalTest.Send(c,"PUT","/preferences",new{defaultReminderOffsetsMinutes=new[]{60}},ClinicalTest.Etag(prefs));Assert.Single(prefs.GetProperty("defaultReminderOffsetsMinutes").EnumerateArray());Assert.Equal(HttpStatusCode.BadRequest,(await Request(c,"PUT","/preferences",new{defaultReminderOffsetsMinutes=new[]{30}},ClinicalTest.Etag(prefs))).StatusCode);
        var cats=await c.GetFromJsonAsync<JsonElement>("/api/v1/categories?pageSize=100");var fallback=cats.GetProperty("items").EnumerateArray().First(x=>x.GetProperty("isFallback").GetBoolean());Assert.Equal(HttpStatusCode.Conflict,(await Request(c,"POST",$"/categories/{ClinicalTest.Id(fallback)}/archive",new{},ClinicalTest.Etag(fallback))).StatusCode);
        var p=await ClinicalTest.Patient(c);var procedure=await ProcedureReviewTests.Create(c,ClinicalTest.Id(p));
        for(var i=0;i<30;i++)procedure=await ClinicalTest.Send(c,"PUT",$"/procedures/{ClinicalTest.Id(procedure)}/review-request",new{pending=i%2==0},ClinicalTest.Etag(procedure));
        var path=$"/api/v1/patients/{ClinicalTest.Id(p)}/timeline";var page=await c.GetFromJsonAsync<JsonElement>(path);var ids=page.GetProperty("items").EnumerateArray().Select(ClinicalTest.Id).ToList();var cursor=page.GetProperty("nextCursor").GetString();Assert.NotNull(cursor);page=await c.GetFromJsonAsync<JsonElement>(path+"?cursor="+Uri.EscapeDataString(cursor));ids.AddRange(page.GetProperty("items").EnumerateArray().Select(ClinicalTest.Id));Assert.Equal(30,ids.Count);Assert.Equal(30,ids.Distinct().Count());
    }
    [Fact] public async Task PasswordProofFailuresPersistAndRevokeSessions()
    {
        using var f=new ApiFixture();using var c=await f.Login(true);var wrong=ApiFixture.Secret();
        for(var i=0;i<5;i++)Assert.Equal(HttpStatusCode.Unauthorized,(await c.PostAsJsonAsync("/api/v1/auth/reauthenticate",new{password=wrong})).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await c.GetAsync("/api/v1/auth/me")).StatusCode);
        var restarted=new LocalStore(Path.Combine(f.DirectoryPath,"tooth-fairy.db"));Assert.True(restarted.Read(t=>t.All<User>(StoreTransaction.Identity).Single(u=>u.Role=="Administrator").LockoutEndAt)>f.Clock.Now);
    }
    [Fact] public async Task AdministratorPagingRejectsStaleCursorAndInvalidFilters()
    {
        using var f=new ApiFixture();using var c=await f.Login(true);var first=await c.GetFromJsonAsync<JsonElement>("/api/v1/admin/users?pageSize=1");Assert.Single(first.GetProperty("items").EnumerateArray());var cursor=Uri.EscapeDataString(first.GetProperty("nextCursor").GetString()!);
        var next=await c.GetFromJsonAsync<JsonElement>("/api/v1/admin/users?pageSize=1&cursor="+cursor);Assert.NotEqual(ClinicalTest.Id(first.GetProperty("items")[0]),ClinicalTest.Id(next.GetProperty("items")[0]));
        var secret=ApiFixture.Secret();await ClinicalTest.Send(c,"POST","/admin/users",new{username="third.doctor",displayName="Sentetik Ortodontist",password=secret,confirmPassword=secret});
        Assert.Equal(HttpStatusCode.Conflict,(await c.GetAsync("/api/v1/admin/users?pageSize=1&cursor="+cursor)).StatusCode);Assert.Equal(HttpStatusCode.BadRequest,(await c.GetAsync("/api/v1/admin/users?isActive=garbage")).StatusCode);
    }
}
