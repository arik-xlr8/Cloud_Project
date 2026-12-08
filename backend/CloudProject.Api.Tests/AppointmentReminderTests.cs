using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ToothFairy;
using Xunit;
public sealed class AppointmentReminderTests
{
    private static object Body(string patient,DateTimeOffset start,int duration=30)=>new{patientId=patient,startAt=start.ToString("O"),durationMinutes=duration,purpose="Sentetik kontrol",notes=(string?)null,reminderOffsetsMinutes=new[]{1440,60}};
    [Fact] public async Task AdjacentAllowedOverlapRejectedAndFailedReschedulePreservesSlot()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=ClinicalTest.Id(await ClinicalTest.Patient(c));var start=f.Clock.Now.AddHours(3);
        var a=await ClinicalTest.Send(c,"POST","/appointments",Body(p,start));var b=await ClinicalTest.Send(c,"POST","/appointments",Body(p,start.AddMinutes(30)));
        using var request=new HttpRequestMessage(HttpMethod.Put,$"/api/v1/appointments/{ClinicalTest.Id(b)}"){Content=JsonContent.Create(Body(p,start.AddMinutes(29)))};request.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());request.Headers.TryAddWithoutValidation("If-Match",ClinicalTest.Etag(b));Assert.Equal(HttpStatusCode.Conflict,(await c.SendAsync(request)).StatusCode);
        var stored=await c.GetFromJsonAsync<JsonElement>($"/api/v1/appointments/{ClinicalTest.Id(b)}");Assert.Equal(start.AddMinutes(30),stored.GetProperty("startAt").GetDateTimeOffset());Assert.NotEqual(ClinicalTest.Id(a),ClinicalTest.Id(b));
    }
    [Fact] public async Task SimultaneousOverlappingCreatesHaveOneWinner()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=ClinicalTest.Id(await ClinicalTest.Patient(c));
        async Task<HttpStatusCode> Create(){using var r=new HttpRequestMessage(HttpMethod.Post,"/api/v1/appointments"){Content=JsonContent.Create(Body(p,f.Clock.Now.AddDays(1)))};r.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());return(await c.SendAsync(r)).StatusCode;}
        var results=await Task.WhenAll(Create(),Create());Assert.Single(results,r=>r==HttpStatusCode.Created);Assert.Single(results,r=>r==HttpStatusCode.Conflict);
    }
    [Fact] public async Task ReminderThresholdDismissalRestartAndCancellation()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=ClinicalTest.Id(await ClinicalTest.Patient(c));var a=await ClinicalTest.Send(c,"POST","/appointments",Body(p,f.Clock.Now.AddHours(25)));
        await ClinicalTest.Send(c,"POST","/reminders/refresh",new{});Assert.Empty((await c.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items").EnumerateArray());
        f.Clock.Now=f.Clock.Now.AddHours(2);using var fresh=await f.Login();await ClinicalTest.Send(fresh,"POST","/reminders/refresh",new{});var r=(await fresh.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items")[0];
        await ClinicalTest.Send(fresh,"PATCH",$"/reminders/{ClinicalTest.Id(r)}/state",new{dismiss=true},ClinicalTest.Etag(r));await ClinicalTest.Send(fresh,"POST","/reminders/refresh",new{});Assert.Empty((await fresh.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items").EnumerateArray());
        var owner=f.Store.Read(t=>t.All<User>(StoreTransaction.Identity).Single(u=>u.Role=="Orthodontist").Id);var restarted=new LocalStore(Path.Combine(f.DirectoryPath,"tooth-fairy.db"));Assert.NotNull(restarted.Read(t=>t.Need<ReminderState>(owner,ClinicalTest.Id(r))).DismissedAt);
        f.Clock.Now=f.Clock.Now.AddHours(22.5);using var hourly=await f.Login();await ClinicalTest.Send(hourly,"POST","/reminders/refresh",new{});var newR=(await hourly.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items")[0];Assert.NotEqual(ClinicalTest.Id(r),ClinicalTest.Id(newR));
        await ClinicalTest.Send(hourly,"POST",$"/appointments/{ClinicalTest.Id(a)}/status",new{status="cancelled"},ClinicalTest.Etag(a));Assert.Empty((await hourly.GetFromJsonAsync<JsonElement>("/api/v1/reminders")).GetProperty("items").EnumerateArray());
    }
    [Fact] public async Task CompletionAndNoShowUseClockWithoutAutomaticWarnings()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=ClinicalTest.Id(await ClinicalTest.Patient(c));var a=await ClinicalTest.Send(c,"POST","/appointments",Body(p,f.Clock.Now.AddMinutes(10)));
        using var early=new HttpRequestMessage(HttpMethod.Post,$"/api/v1/appointments/{ClinicalTest.Id(a)}/status"){Content=JsonContent.Create(new{status="noShow"})};early.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());early.Headers.TryAddWithoutValidation("If-Match",ClinicalTest.Etag(a));Assert.Equal(HttpStatusCode.Conflict,(await c.SendAsync(early)).StatusCode);
        f.Clock.Now=f.Clock.Now.AddMinutes(41);using var fresh=await f.Login();await ClinicalTest.Send(fresh,"POST",$"/appointments/{ClinicalTest.Id(a)}/status",new{status="noShow"},ClinicalTest.Etag(a));var history=await fresh.GetFromJsonAsync<JsonElement>($"/api/v1/patients/{p}/warnings");Assert.Empty(history.GetProperty("items").EnumerateArray());
    }
}
