using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ToothFairy;
using Xunit;

public sealed class Phase25AppointmentTests
{
    private static object Body(string patient,string start,string? sameDay=null,string? custom=null)=>new{patientId=patient,startAt=start,durationMinutes=30,purpose="Sentetik randevu",reminderOffsetsMinutes=Array.Empty<int>(),sameDayReminderTime=sameDay,customReminderAt=custom};
    private static async Task<HttpStatusCode> CreateStatus(HttpClient c,object body)
    {
        using var request=new HttpRequestMessage(HttpMethod.Post,"/api/v1/appointments"){Content=JsonContent.Create(body)};
        request.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());return(await c.SendAsync(request)).StatusCode;
    }
    [Theory]
    [InlineData("2026-12-08T15:00:00+03:00","08:00","2026-12-08T05:00:00Z")]
    [InlineData("2026-12-08T06:00:00+03:00","05:30","2026-12-08T02:30:00Z")]
    [InlineData("2026-12-08T01:00:00+03:00","00:30","2026-12-07T21:30:00Z")]
    public async Task SameDayUsesIstanbulCalendarAndPersistsReadDismissState(string start,string time,string due)
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));
        var a=await ClinicalTest.Send(c,"POST","/appointments",Body(patient,start,time));
        var owner=f.Store.Read(t=>t.All<User>(StoreTransaction.Identity).Single(u=>u.Role=="Orthodontist").Id);
        var reopened=new LocalStore(Path.Combine(f.DirectoryPath,"tooth-fairy.db"));
        var stored=reopened.Read(t=>t.Need<Appointment>(owner,ClinicalTest.Id(a)));
        Assert.Equal(time,stored.SameDayReminderTime);Assert.Equal(Rules.Instant(due),AppointmentReminders.SameDayAt(stored));
        f.Clock.Now=Rules.Instant(due).AddSeconds(-1);using var before=await f.Login();
        Assert.Empty((await before.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items").EnumerateArray());
        f.Clock.Now=Rules.Instant(due);using var reached=await f.Login();await ClinicalTest.Send(reached,"POST","/reminders/refresh",new{});
        var reminder=(await reached.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items")[0];
        reminder=await ClinicalTest.Send(reached,"PATCH",$"/reminders/{ClinicalTest.Id(reminder)}/state",new{isRead=true},ClinicalTest.Etag(reminder));
        await ClinicalTest.Send(reached,"POST","/reminders/refresh",new{});
        var rows=(await reached.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items");Assert.Single(rows.EnumerateArray());Assert.True(rows[0].GetProperty("isRead").GetBoolean());
        await ClinicalTest.Send(reached,"PATCH",$"/reminders/{ClinicalTest.Id(reminder)}/state",new{dismiss=true},ClinicalTest.Etag(reminder));
        Assert.Empty((await reached.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items").EnumerateArray());
        Assert.NotNull(reopened.Read(t=>t.Need<ReminderState>(owner,ClinicalTest.Id(reminder))).DismissedAt);
    }
    [Theory]
    [InlineData("2026-12-08T09:00:00+03:00")]
    [InlineData("2026-12-07T18:00:00+03:00")]
    public async Task CustomReminderAcceptsSameAndEarlierCalendarDates(string custom)
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));
        var a=await ClinicalTest.Send(c,"POST","/appointments",Body(patient,"2026-12-08T15:00:00+03:00",custom:custom));
        Assert.Equal(Rules.Instant(custom),a.GetProperty("customReminderAt").GetDateTimeOffset());
        f.Clock.Now=Rules.Instant(custom);using var reached=await f.Login();await ClinicalTest.Send(reached,"POST","/reminders/refresh",new{});
        Assert.Single((await reached.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items").EnumerateArray());
    }
    [Theory]
    [InlineData("15:01",null)]
    [InlineData("15:00",null)]
    [InlineData("25:00",null)]
    [InlineData(null,"2026-12-08T15:01:00+03:00")]
    [InlineData(null,"2026-12-08T15:00:00+03:00")]
    [InlineData(null,"2026-12-08T14:00:00")]
    public async Task InvalidOrNonPriorReminderIsRejected(string? time,string? custom)
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));
        Assert.Equal(HttpStatusCode.BadRequest,await CreateStatus(c,Body(patient,"2026-12-08T15:00:00+03:00",time,custom)));
        Assert.Empty((await c.GetFromJsonAsync<JsonElement>($"/api/v1/patients/{patient}/appointments")).GetProperty("items").EnumerateArray());
    }
    [Fact] public async Task ReschedulingRejectsStaleCustomTimeAndNewReminderRevisionReplacesOld()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));
        var a=await ClinicalTest.Send(c,"POST","/appointments",Body(patient,"2026-12-08T15:00:00+03:00","08:00","2026-12-08T14:00:00+03:00"));
        using var request=new HttpRequestMessage(HttpMethod.Put,$"/api/v1/appointments/{ClinicalTest.Id(a)}"){Content=JsonContent.Create(Body(patient,"2026-12-08T13:00:00+03:00","08:00","2026-12-08T14:00:00+03:00"))};
        request.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());request.Headers.TryAddWithoutValidation("If-Match",ClinicalTest.Etag(a));Assert.Equal(HttpStatusCode.BadRequest,(await c.SendAsync(request)).StatusCode);
        var stored=await c.GetFromJsonAsync<JsonElement>($"/api/v1/appointments/{ClinicalTest.Id(a)}");Assert.Equal(a.GetProperty("startAt").GetString(),stored.GetProperty("startAt").GetString());
        a=await ClinicalTest.Send(c,"PUT",$"/appointments/{ClinicalTest.Id(a)}",Body(patient,"2026-12-08T15:00:00+03:00","09:00"),ClinicalTest.Etag(a));
        Assert.Equal(2,a.GetProperty("scheduleRevision").GetInt32());Assert.Equal(JsonValueKind.Null,a.GetProperty("customReminderAt").ValueKind);
    }
    [Fact] public async Task MultipleProcedureLinksAppearAcrossViewsCanBeReassignedButNotRemoved()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));
        var a=await ClinicalTest.Send(c,"POST","/appointments",Body(patient,"2026-12-08T15:00:00+03:00"));
        var b=await ClinicalTest.Send(c,"POST","/appointments",Body(patient,"2026-12-08T16:00:00+03:00"));
        object ProcedureBody(string? appointment)=>new{patientId=patient,appointmentId=appointment,procedureCategoryId="category:procedure:1",scope="selectedTeeth",selectedTeeth=new[]{11,21}};
        var p=await ClinicalTest.Send(c,"POST","/procedures",ProcedureBody(ClinicalTest.Id(a)));
        var p2=await ClinicalTest.Send(c,"POST","/procedures",ProcedureBody(ClinicalTest.Id(a)));
        p=await ClinicalTest.Send(c,"PUT",$"/procedures/{ClinicalTest.Id(p)}/review-request",new{pending=true},ClinicalTest.Etag(p));
        async Task<JsonElement> ReadA()=>await c.GetFromJsonAsync<JsonElement>($"/api/v1/appointments/{ClinicalTest.Id(a)}");
        var links=(await ReadA()).GetProperty("linkedProcedures");Assert.Equal(2,links.GetArrayLength());
        var linked=links.EnumerateArray().Single(x=>ClinicalTest.Id(x)==ClinicalTest.Id(p));Assert.True(linked.GetProperty("reviewPending").GetBoolean());Assert.Equal("Ortodontik kontrol",linked.GetProperty("name").GetString());Assert.Equal(2,linked.GetProperty("selectedTeeth").GetArrayLength());Assert.False(linked.TryGetProperty("clinicalNotes",out _));
        foreach(var path in new[]{"/appointments?from=2026-12-08T00:00:00Z&to=2026-12-09T00:00:00Z",$"/patients/{patient}/appointments"})
        {var rows=(await c.GetFromJsonAsync<JsonElement>("/api/v1"+path)).GetProperty("items");Assert.Equal(2,rows.EnumerateArray().Single(x=>ClinicalTest.Id(x)==ClinicalTest.Id(a)).GetProperty("linkedProcedures").GetArrayLength());}
        var upcoming=(await c.GetFromJsonAsync<JsonElement>("/api/v1/dashboard")).GetProperty("upcomingAppointments");Assert.Equal(2,upcoming[0].GetProperty("linkedProcedures").GetArrayLength());
        p=await ClinicalTest.Send(c,"PUT",$"/procedures/{ClinicalTest.Id(p)}",ProcedureBody(ClinicalTest.Id(b)),ClinicalTest.Etag(p));
        Assert.Single((await ReadA()).GetProperty("linkedProcedures").EnumerateArray());
        using var unlink=new HttpRequestMessage(HttpMethod.Put,$"/api/v1/procedures/{ClinicalTest.Id(p2)}"){Content=JsonContent.Create(ProcedureBody(null))};unlink.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());unlink.Headers.TryAddWithoutValidation("If-Match",ClinicalTest.Etag(p2));Assert.Equal(HttpStatusCode.BadRequest,(await c.SendAsync(unlink)).StatusCode);Assert.Single((await ReadA()).GetProperty("linkedProcedures").EnumerateArray());
        f.Clock.Now=Rules.Instant("2026-12-08T16:00:00+03:00");using var later=await f.Login();await ClinicalTest.Send(later,"POST",$"/appointments/{ClinicalTest.Id(b)}/status",new{status="completed"},ClinicalTest.Etag(b));
        var unchanged=await later.GetFromJsonAsync<JsonElement>($"/api/v1/procedures/{ClinicalTest.Id(p)}");Assert.Equal("planned",unchanged.GetProperty("status").GetString());Assert.True(unchanged.GetProperty("review").GetProperty("pending").GetBoolean());
    }
}
