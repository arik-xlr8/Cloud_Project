using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ToothFairy;
using Xunit;

public sealed class VisitProcedureTests
{
    private static object Visit(string patient,string start)=>new{patientId=patient,startAt=start,durationMinutes=30,purpose="Sentetik ziyaret",reminderOffsetsMinutes=Array.Empty<int>()};
    private static async Task<HttpStatusCode> Status(HttpClient c,string method,string path,object body,string? etag=null)
    {
        using var request=new HttpRequestMessage(new HttpMethod(method),"/api/v1"+path){Content=JsonContent.Create(body)};
        request.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());if(etag!=null)request.Headers.TryAddWithoutValidation("If-Match",etag);
        using var response=await c.SendAsync(request);return response.StatusCode;
    }
    [Fact] public async Task NewProcedureRequiresOwnedSamePatientAppointmentAndRejectsIndependentDate()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);
        var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));var other=ClinicalTest.Id(await ClinicalTest.Patient(c,"Demo Başka"));
        var a=await ClinicalTest.Send(c,"POST","/appointments",Visit(patient,"2026-12-08T00:30:00+03:00"));
        Assert.Equal(HttpStatusCode.BadRequest,await Status(c,"POST","/procedures",ProcedureReviewTests.Body(patient)));
        Assert.Equal(HttpStatusCode.NotFound,await Status(c,"POST","/procedures",ProcedureReviewTests.Body(patient,"missing")));
        Assert.Equal(HttpStatusCode.BadRequest,await Status(c,"POST","/procedures",ProcedureReviewTests.Body(other,ClinicalTest.Id(a))));
        var body=ClinicalService.Extend(ProcedureReviewTests.Body(patient,ClinicalTest.Id(a)),new{plannedDate="2099-01-01"});
        Assert.Equal(HttpStatusCode.BadRequest,await Status(c,"POST","/procedures",body));
        var p=await ClinicalTest.Send(c,"POST","/procedures",ProcedureReviewTests.Body(patient,ClinicalTest.Id(a)));
        Assert.Equal("2026-12-08",p.GetProperty("plannedDate").GetString());
        Assert.Equal(ClinicalTest.Id(a),p.GetProperty("appointment").GetProperty("id").GetString());
        var foreignOwner="foreign-workspace";var foreign=new Appointment{PatientId=patient,StartAt=f.Clock.Now.AddHours(5)};
        f.Store.Write(t=>{t.Put(foreignOwner,foreign,f.Clock.Now);return 0;});
        Assert.Equal(HttpStatusCode.NotFound,await Status(c,"POST","/procedures",ProcedureReviewTests.Body(patient,foreign.Id)));
    }
    [Fact] public async Task EditAndReplanMovePendingDatesAtomicallyWhileCompletedHistorySurvives()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);
        var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));var a=await ClinicalTest.Send(c,"POST","/appointments",Visit(patient,"2026-12-08T15:00:00+03:00"));
        var pending=await ClinicalTest.Send(c,"POST","/procedures",ProcedureReviewTests.Body(patient,ClinicalTest.Id(a)));
        var done=await ClinicalTest.Send(c,"POST","/procedures",ProcedureReviewTests.Body(patient,ClinicalTest.Id(a)));
        f.Clock.Now=Rules.Instant("2026-12-08T15:10:00+03:00");
        done=await ClinicalTest.Send(c,"POST",$"/procedures/{ClinicalTest.Id(done)}/status",new{status="completed"},ClinicalTest.Etag(done));
        a=await ClinicalTest.Send(c,"PUT",$"/appointments/{ClinicalTest.Id(a)}",Visit(patient,"2026-12-09T00:30:00+03:00"),ClinicalTest.Etag(a));
        var moved=await c.GetFromJsonAsync<JsonElement>($"/api/v1/procedures/{ClinicalTest.Id(pending)}");
        Assert.Equal("2026-12-09",moved.GetProperty("plannedDate").GetString());Assert.NotEqual(ClinicalTest.Etag(pending),ClinicalTest.Etag(moved));
        Assert.Equal(HttpStatusCode.PreconditionFailed,await Status(c,"PUT",$"/procedures/{ClinicalTest.Id(pending)}",ProcedureReviewTests.Body(patient,ClinicalTest.Id(a)),ClinicalTest.Etag(pending)));
        a=await ClinicalTest.Send(c,"POST",$"/appointments/{ClinicalTest.Id(a)}/status",new{status="planned",startAt="2026-12-10T09:00:00+03:00"},ClinicalTest.Etag(a));
        moved=await c.GetFromJsonAsync<JsonElement>($"/api/v1/procedures/{ClinicalTest.Id(pending)}");Assert.Equal("2026-12-10",moved.GetProperty("plannedDate").GetString());
        var historical=await c.GetFromJsonAsync<JsonElement>($"/api/v1/procedures/{ClinicalTest.Id(done)}");
        Assert.Equal("2026-12-08",historical.GetProperty("plannedDate").GetString());Assert.Equal(done.GetProperty("completedAt").GetString(),historical.GetProperty("completedAt").GetString());
        var filtered=(await c.GetFromJsonAsync<JsonElement>("/api/v1/procedures?plannedFrom=2026-12-10&plannedTo=2026-12-10")).GetProperty("items");Assert.Single(filtered.EnumerateArray());
        var blocker=await ClinicalTest.Send(c,"POST","/appointments",Visit(patient,"2026-12-11T09:00:00+03:00"));
        Assert.Equal(HttpStatusCode.Conflict,await Status(c,"PUT",$"/appointments/{ClinicalTest.Id(a)}",Visit(patient,blocker.GetProperty("startAt").GetString()!),ClinicalTest.Etag(a)));
        var unchanged=await c.GetFromJsonAsync<JsonElement>($"/api/v1/procedures/{ClinicalTest.Id(pending)}");Assert.Equal(ClinicalTest.Etag(moved),ClinicalTest.Etag(unchanged));
        var owner=f.Store.Read(t=>t.All<User>(StoreTransaction.Identity).Single(u=>u.Role=="Orthodontist").Id);
        var reopened=new LocalStore(Path.Combine(f.DirectoryPath,"tooth-fairy.db"));Assert.Equal("2026-12-10",reopened.Read(t=>t.Need<Procedure>(owner,ClinicalTest.Id(pending))).PlannedDate);
    }
    [Theory]
    [InlineData("cancelled")]
    [InlineData("noShow")]
    public async Task UnattendedVisitDoesNotCompleteProceduresAndBlocksNewWork(string visitStatus)
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);
        var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));var p=await ProcedureReviewTests.Create(c,patient);var appointmentId=p.GetProperty("appointmentId").GetString()!;
        var a=await c.GetFromJsonAsync<JsonElement>("/api/v1/appointments/"+appointmentId);f.Clock.Now=Rules.Instant("2026-12-08T16:00:00+03:00");
        await ClinicalTest.Send(c,"POST",$"/appointments/{appointmentId}/status",new{status=visitStatus},ClinicalTest.Etag(a));
        var unchanged=await c.GetFromJsonAsync<JsonElement>($"/api/v1/procedures/{ClinicalTest.Id(p)}");Assert.Equal("planned",unchanged.GetProperty("status").GetString());Assert.Equal(JsonValueKind.Null,unchanged.GetProperty("completedAt").ValueKind);
        Assert.Equal(HttpStatusCode.Conflict,await Status(c,"POST","/procedures",ProcedureReviewTests.Body(patient,appointmentId)));
        Assert.Equal(HttpStatusCode.Conflict,await Status(c,"POST",$"/procedures/{ClinicalTest.Id(p)}/status",new{status="completed"},ClinicalTest.Etag(unchanged)));
    }
    [Fact] public async Task LegacyUnlinkedRecordsKeepTheirDateNotesAndHistoryUntilExplicitlyLinked()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));
        var owner=f.Store.Read(t=>t.All<User>(StoreTransaction.Identity).Single(u=>u.Role=="Orthodontist").Id);
        var legacy=new Procedure{PatientId=patient,ProcedureCategoryId="category:procedure:1",PlannedDate="2026-10-01",ClinicalNotes="Sentetik eski kayıt",Status="completed",CompletedAt=f.Clock.Now.AddDays(-20)};
        f.Store.Write(t=>{t.Put(owner,legacy,f.Clock.Now);t.Put(owner,new ClinicalEvent{PatientId=patient,ProcedureId=legacy.Id,Kind="review",Action="shown"},f.Clock.Now);return 0;});
        var edited=await ClinicalTest.Send(c,"PUT","/procedures/"+legacy.Id,ProcedureReviewTests.Body(patient),legacy.Etag);
        Assert.Equal("2026-10-01",edited.GetProperty("plannedDate").GetString());Assert.Equal(legacy.CompletedAt,edited.GetProperty("completedAt").GetDateTimeOffset());
        var a=await ClinicalTest.Send(c,"POST","/appointments",Visit(patient,"2026-12-08T15:00:00+03:00"));
        edited=await ClinicalTest.Send(c,"PUT","/procedures/"+legacy.Id,ProcedureReviewTests.Body(patient,ClinicalTest.Id(a)),ClinicalTest.Etag(edited));
        Assert.Equal("2026-10-01",edited.GetProperty("plannedDate").GetString());Assert.Equal(legacy.CompletedAt,edited.GetProperty("completedAt").GetDateTimeOffset());
        Assert.Single((await c.GetFromJsonAsync<JsonElement>($"/api/v1/procedures/{legacy.Id}/history")).GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.BadRequest,await Status(c,"PUT","/procedures/"+legacy.Id,ProcedureReviewTests.Body(patient),ClinicalTest.Etag(edited)));
    }
}
