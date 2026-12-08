using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ToothFairy;
using Xunit;
public sealed class ProcedureReviewTests
{
    public static object Body(string patient,string? appointment=null)=>new{patientId=patient,appointmentId=appointment,procedureCategoryId="category:procedure:1",scope="selectedTeeth",selectedTeeth=new[]{11,21,36},clinicalNotes="Sentetik işlem notu"};
    public static async Task<JsonElement> Create(HttpClient c,string patient)
    {
        var a=await ClinicalTest.Send(c,"POST","/appointments",new{patientId=patient,startAt="2026-12-08T15:00:00+03:00",durationMinutes=30,purpose="Sentetik ziyaret",reminderOffsetsMinutes=Array.Empty<int>()});
        return await ClinicalTest.Send(c,"POST","/procedures",Body(patient,ClinicalTest.Id(a)));
    }
    [Fact] public async Task ProcedureCompletionReversalRetainsHistoryAndReviewIndependence()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var patient=ClinicalTest.Id(await ClinicalTest.Patient(c));var p=await Create(c,patient);
        p=await ClinicalTest.Send(c,"PUT",$"/procedures/{ClinicalTest.Id(p)}/review-request",new{pending=true},ClinicalTest.Etag(p));p=await ClinicalTest.Send(c,"POST",$"/procedures/{ClinicalTest.Id(p)}/status",new{status="completed"},ClinicalTest.Etag(p));Assert.True(p.GetProperty("review").GetProperty("pending").GetBoolean());Assert.Equal(f.Clock.Now,p.GetProperty("completedAt").GetDateTimeOffset());
        p=await ClinicalTest.Send(c,"POST",$"/procedures/{ClinicalTest.Id(p)}/status",new{status="planned"},ClinicalTest.Etag(p));Assert.Equal(JsonValueKind.Null,p.GetProperty("completedAt").ValueKind);var h=await c.GetFromJsonAsync<JsonElement>($"/api/v1/procedures/{ClinicalTest.Id(p)}/history");Assert.Equal(3,h.GetProperty("items").GetArrayLength());
    }
    [Fact] public async Task ReviewReactivationRejectsOldCycleAndRetainsShownHistory()
    {
        using var f=new ApiFixture();using var c=await f.Login();await ClinicalTest.Initialize(c);var p=await Create(c,ClinicalTest.Id(await ClinicalTest.Patient(c)));var id=ClinicalTest.Id(p);
        p=await ClinicalTest.Send(c,"PUT",$"/procedures/{id}/review-request",new{pending=true},ClinicalTest.Etag(p));var cycle=p.GetProperty("review").GetProperty("cycleId").GetString();p=await ClinicalTest.Send(c,"PUT",$"/procedures/{id}/review-request",new{pending=true},ClinicalTest.Etag(p));
        var history=await c.GetFromJsonAsync<JsonElement>($"/api/v1/procedures/{id}/reviews");Assert.Single(history.GetProperty("items").EnumerateArray());
        p=await ClinicalTest.Send(c,"POST",$"/procedures/{id}/review-shown",new{cycleId=cycle,notes="Sentetik gösterim"},ClinicalTest.Etag(p));Assert.False(p.GetProperty("review").GetProperty("pending").GetBoolean());p=await ClinicalTest.Send(c,"PUT",$"/procedures/{id}/review-request",new{pending=true},ClinicalTest.Etag(p));Assert.NotEqual(cycle,p.GetProperty("review").GetProperty("cycleId").GetString());
        using var stale=new HttpRequestMessage(HttpMethod.Post,$"/api/v1/procedures/{id}/review-shown"){Content=JsonContent.Create(new{cycleId=cycle})};stale.Headers.Add("Idempotency-Key",Guid.NewGuid().ToString());stale.Headers.TryAddWithoutValidation("If-Match",ClinicalTest.Etag(p));Assert.Equal(HttpStatusCode.Conflict,(await c.SendAsync(stale)).StatusCode);
        p=await ClinicalTest.Send(c,"PUT",$"/procedures/{id}/review-request",new{pending=false},ClinicalTest.Etag(p));Assert.False(p.GetProperty("review").GetProperty("pending").GetBoolean());history=await c.GetFromJsonAsync<JsonElement>($"/api/v1/procedures/{id}/reviews");Assert.Equal(4,history.GetProperty("items").GetArrayLength());
    }
    [Theory] [InlineData("wholeMouth",new int[]{11})] [InlineData("selectedTeeth",new int[]{})] [InlineData("selectedTeeth",new[]{11,11})] [InlineData("selectedTeeth",new[]{19})] [InlineData("selectedTeeth",new[]{51})]
    public void InvalidToothSelectionsRejected(string scope,int[] teeth)=>Assert.Throws<DomainException>(()=>Rules.Teeth(scope,teeth));
    [Fact] public void AllPermanentTeethAndWholeMouthAreValid(){Rules.Teeth("wholeMouth",[]);Rules.Teeth("selectedTeeth",Enumerable.Range(1,4).SelectMany(q=>Enumerable.Range(1,8).Select(n=>q*10+n)).ToArray());}
}
