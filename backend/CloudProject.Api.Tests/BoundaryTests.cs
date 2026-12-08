using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ToothFairy;
using Xunit;
public sealed class BoundaryTests
{
    [Fact] public void ProductionRejectsDevelopmentAdapter()
    {
        var builder=WebApplication.CreateBuilder(new WebApplicationOptions{EnvironmentName="Production",ContentRootPath=Path.GetTempPath()});
        builder.Configuration["Local:Enabled"]="true";
        Assert.Throws<InvalidOperationException>(()=>builder.AddLocalApplication());
    }
    [Fact] public async Task MidnightIntersectionAndCancelledSlotReuse()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var id=ClinicalTest.Id(await ClinicalTest.Patient(c));
        var body=new{patientId=id,startAt="2026-12-08T23:45:00+03:00",durationMinutes=30,purpose="Sentetik gece kontrolü",reminderOffsetsMinutes=Array.Empty<int>()};
        var a=await ClinicalTest.Send(c,"POST","/appointments",body);
        var range=await c.GetFromJsonAsync<JsonElement>("/api/v1/appointments?from=2026-12-09T00:00:00%2B03:00&to=2026-12-10T00:00:00%2B03:00");Assert.Single(range.GetProperty("items").EnumerateArray());
        await ClinicalTest.Send(c,"POST",$"/appointments/{ClinicalTest.Id(a)}/status",new{status="cancelled"},ClinicalTest.Etag(a));
        var replacement=await ClinicalTest.Send(c,"POST","/appointments",body);Assert.NotEqual(ClinicalTest.Id(a),ClinicalTest.Id(replacement));
    }
    [Fact] public async Task TemporaryPasswordExpiresAndStaleAdminProofIsRejected()
    {
        using var f=new ApiFixture();using var c=await f.Login(true);var password=ApiFixture.Secret();var input=new{username="temporary.test",displayName="Sentetik Hesap",password,confirmPassword=password};
        (await c.PostAsJsonAsync("/api/v1/admin/users",input)).EnsureSuccessStatusCode();f.Clock.Now=f.Clock.Now.AddMinutes(6);
        Assert.Equal(HttpStatusCode.Forbidden,(await c.PostAsJsonAsync("/api/v1/admin/users",input)).StatusCode);
        f.Clock.Now=f.Clock.Now.AddHours(24);using var anonymous=f.Client();await ApiFixture.Csrf(anonymous);
        Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.PostAsJsonAsync("/api/v1/auth/login",new{username=input.username,password})).StatusCode);
    }
    [Fact] public async Task SimultaneousCanonicalUserCreationHasOneWinner()
    {
        using var f=new ApiFixture();using var c=await f.Login(true);var password=ApiFixture.Secret();
        Task<HttpResponseMessage> Create(string name)=>c.PostAsJsonAsync("/api/v1/admin/users",new{username=name,displayName="Sentetik",password,confirmPassword=password});
        var results=await Task.WhenAll(Create("IŞIK.TEST"),Create("ışık.test"));Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Created);Assert.Single(results,r=>r.StatusCode==HttpStatusCode.Conflict);
    }
    [Fact] public async Task PatientArchiveAndWarningCreateSerializeWithoutLostHistory()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=await ClinicalTest.Patient(c);var id=ClinicalTest.Id(p);
        async Task<HttpResponseMessage> Send(string suffix,object body,string? etag=null){using var req=new HttpRequestMessage(HttpMethod.Post,$"/api/v1/patients/{id}/{suffix}"){Content=JsonContent.Create(body)};req.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());if(etag!=null)req.Headers.TryAddWithoutValidation("If-Match",etag);return await c.SendAsync(req);}
        var results=await Task.WhenAll(Send("archive",new{},ClinicalTest.Etag(p)),Send("warnings",new{category="other"}));Assert.Equal(HttpStatusCode.OK,results[0].StatusCode);Assert.Contains(results[1].StatusCode,new[]{HttpStatusCode.Created,HttpStatusCode.Conflict});
        Assert.Equal(HttpStatusCode.Conflict,(await Send("warnings",new{category="other"})).StatusCode);var current=await c.GetFromJsonAsync<JsonElement>($"/api/v1/patients/{id}");Assert.Equal(results[1].StatusCode==HttpStatusCode.Created?1:0,current.GetProperty("activeWarningCount").GetInt32());
    }
    private sealed class PausedStorage : IPrivateAttachmentStorage
    {
        public TaskCompletionSource Started {get;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Continue {get;}=new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool Exists {get;private set;}
        public async Task Write(string id,byte[] original,byte[] thumbnail,CancellationToken cancellation){Started.SetResult();await Continue.Task.WaitAsync(cancellation);Exists=true;}
        public Stream Read(string id,string variant)=>throw new InvalidOperationException();
        public void Delete(string id)=>Exists=false;
        public bool Complete(string id)=>Exists;
    }
    [Fact] public async Task DeleteDuringProcessingPreventsLateReadyAndRemovesPrivateBytes()
    {
        var storage=new PausedStorage();using var f=new ApiFixture(s=>{s.RemoveAll<IPrivateAttachmentStorage>();s.AddSingleton<IPrivateAttachmentStorage>(storage);});using var c=await f.Login();await ClinicalTest.Initialize(c);var id=ClinicalTest.Id(await ClinicalTest.Patient(c));
        var upload=AttachmentTests.Upload(c,id,AttachmentTests.SyntheticImage());await storage.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var list=await c.GetFromJsonAsync<JsonElement>($"/api/v1/patients/{id}/attachments");var a=list.GetProperty("items")[0];Assert.Equal("processing",a.GetProperty("status").GetString());
        await ClinicalTest.Send(c,"DELETE",$"/attachments/{ClinicalTest.Id(a)}",new{},ClinicalTest.Etag(a));storage.Continue.SetResult();var result=await(await upload).Content.ReadFromJsonAsync<JsonElement>();Assert.Equal("deleted",result.GetProperty("status").GetString());Assert.False(storage.Exists);Assert.Equal(HttpStatusCode.NotFound,(await c.GetAsync($"/api/v1/attachments/{ClinicalTest.Id(a)}/content")).StatusCode);
    }
}
