namespace ToothFairy;
public sealed record ProcedureInput(string PatientId,string? AppointmentId,string ProcedureCategoryId,string Scope,int[] SelectedTeeth,string? ClinicalNotes);
public sealed record ProcedureStatusInput(string Status,string? CompletedAt);
public sealed record ReviewInput(bool Pending);
public sealed record ShownInput(string CycleId,string? Notes);
public static class ProcedureEndpoints
{
    public static object View(IStoreTransaction t,string owner,Procedure p,ClinicalService s,Dictionary<string,int>? counts=null)
    {
        var appointment=p.AppointmentId==null?null:t.Need<Appointment>(owner,p.AppointmentId);
        return ClinicalService.Extend(p,new{plannedDate=ProcedureSchedule.Date(t,owner,p),appointment=appointment==null?null:new{appointment.Id,appointment.StartAt,appointment.Status},patient=s.PatientView(t,owner,t.Need<Patient>(owner,p.PatientId),counts,true)});
    }
    public static void MapProcedures(this WebApplication app)
    {
        var api=app.MapGroup("/api/v1");
        api.MapGet("/procedures",(HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>
        {
            var q=c.Request.Query;if(q["patientId"].Count>0)s.Parent(t,o,q["patientId"]!);var counts=t.WarningCounts(o);var tooth=0;if(q["tooth"].Count>0)Rules.Require(int.TryParse(q["tooth"],out tooth)&&tooth/10 is >=1 and <=4&&tooth%10 is >=1 and <=8);
            DateTimeOffset? from=q["completedFrom"].Count>0?Rules.Instant(q["completedFrom"]!):null;DateTimeOffset? to=q["completedTo"].Count>0?Rules.Instant(q["completedTo"]!):null;
            return s.Page(c,t,(q["patientId"].Count>0?t.PatientChildren<Procedure>(o,q["patientId"]!):t.All<Procedure>(o)).Where(p=>(q["categoryId"].Count==0||p.ProcedureCategoryId==q["categoryId"])&&(q["status"].Count==0||p.Status==q["status"])&&(tooth==0||p.SelectedTeeth.Contains(tooth))&&(q["plannedFrom"].Count==0||Rules.Date(ProcedureSchedule.Date(t,o,p))>=Rules.Date(q["plannedFrom"]!))&&(q["plannedTo"].Count==0||Rules.Date(ProcedureSchedule.Date(t,o,p))<=Rules.Date(q["plannedTo"]!))&&(from==null||p.CompletedAt>=from)&&(to==null||p.CompletedAt<to)).OrderByDescending(p=>ProcedureSchedule.Date(t,o,p)).ThenBy(p=>p.Id).Select(p=>View(t,o,p,s,counts)));
        }));
        api.MapGet("/procedures/{id}",(string id,HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>View(t,o,t.Need<Procedure>(o,id),s)));
        api.MapPost("/procedures",(ProcedureInput input,HttpContext c,ClinicalService s)=>
        {
            var result=s.Command(c,"procedure.create",input,(t,o)=>{s.Parent(t,o,input.PatientId,true);var p=new Procedure{PatientId=input.PatientId};Write(t,o,p,input,s,true);t.Put(o,p,s.Now);return p;},(t,o,p)=>View(t,o,p,s));return Results.Created("/api/v1/procedures",result);
        });
        api.MapPut("/procedures/{id}",(string id,ProcedureInput input,HttpContext c,ClinicalService s)=>s.Command(c,$"procedure.edit:{id}",input,(t,o)=>{var p=t.Need<Procedure>(o,id);Rules.Match(p,c.Etag());Rules.Require(p.PatientId==input.PatientId,"patient_immutable","İşlemin hastası değiştirilemez.");Write(t,o,p,input,s);t.Put(o,p,s.Now);return p;},(t,o,p)=>View(t,o,p,s)));
        api.MapPost("/procedures/{id}/status",(string id,ProcedureStatusInput input,HttpContext c,ClinicalService s)=>s.Command(c,$"procedure.status:{id}",input,(t,o)=>
        {
            var p=t.Need<Procedure>(o,id);Rules.Match(p,c.Etag());var patient=s.Parent(t,o,p.PatientId);Rules.Require(input.Status is "planned" or "inProgress" or "completed" or "cancelled");Rules.Require(input.Status=="completed"||input.CompletedAt==null);
            if(p.AppointmentId is { } appointmentId&&input.Status is "inProgress" or "completed")
                Rules.Require(t.Need<Appointment>(o,appointmentId).Status is not ("cancelled" or "noShow"),"appointment_unavailable","İptal edilen veya gelinmeyen randevuda işlem yapılamaz. Önce randevuyu yeniden planlayın.",409);
            DateTimeOffset? completion=input.Status=="completed"?(input.CompletedAt!=null?Rules.Instant(input.CompletedAt):p.Status=="completed"?p.CompletedAt:s.Now):null;
            Rules.Require(completion==null||completion<=s.Now&&Rules.LocalDate(completion.Value)>=Rules.Date(patient.TreatmentStartDate),"invalid_completion","Tamamlanma tarihi tedavi başlangıcından önce veya gelecekte olamaz.");
            if(p.Status!=input.Status||p.CompletedAt!=completion)t.Put(o,new ClinicalEvent{PatientId=p.PatientId,ProcedureId=p.Id,Kind="procedure",Action=p.Status==input.Status?"completionCorrected":"statusChanged",PreviousStatus=p.Status,NewStatus=input.Status,PreviousCompletedAt=p.CompletedAt,NewCompletedAt=completion},s.Now);
            p.PlannedDate=ProcedureSchedule.Date(t,o,p);p.Status=input.Status;p.CompletedAt=completion;p.PlannedDate=ProcedureSchedule.Date(t,o,p);t.Put(o,p,s.Now);return p;
        },(t,o,p)=>View(t,o,p,s)));
        api.MapPut("/procedures/{id}/review-request",(string id,ReviewInput input,HttpContext c,ClinicalService s)=>s.Command(c,$"review.request:{id}",input,(t,o)=>
        {
            var p=t.Need<Procedure>(o,id);Rules.Match(p,c.Etag());if(p.Review.Pending==input.Pending)return p;
            if(input.Pending){p.Review.CycleId=Guid.NewGuid().ToString();p.Review.RequestedAt=s.Now;}
            t.Put(o,new ClinicalEvent{PatientId=p.PatientId,ProcedureId=p.Id,Kind="review",Action=input.Pending?"requested":"withdrawn",CycleId=p.Review.CycleId},s.Now);
            p.Review.Pending=input.Pending;t.Put(o,p,s.Now);return p;
        },(t,o,p)=>View(t,o,p,s)));
        api.MapPost("/procedures/{id}/review-shown",(string id,ShownInput input,HttpContext c,ClinicalService s)=>s.Command(c,$"review.shown:{id}",input,(t,o)=>
        {
            var p=t.Need<Procedure>(o,id);Rules.Match(p,c.Etag());Rules.Require(p.Review.Pending&&p.Review.CycleId==input.CycleId,"review_cycle_changed","Kontrol talebi değişti. Güncel kaydı yükleyin.",409);
            t.Put(o,new ClinicalEvent{PatientId=p.PatientId,ProcedureId=p.Id,Kind="review",Action="shown",CycleId=p.Review.CycleId,Notes=Rules.Optional(input.Notes,2000)},s.Now);
            p.Review.Pending=false;p.Review.LastShownAt=s.Now;t.Put(o,p,s.Now);return p;
        },(t,o,p)=>View(t,o,p,s)));
        foreach(var name in new[]{"reviews","history"})
        {
            var history=name;api.MapGet($"/procedures/{{id}}/{history}",(string id,HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>{t.Need<Procedure>(o,id);return s.Page(c,t,t.All<ClinicalEvent>(o).Where(e=>e.ProcedureId==id&&(history!="reviews"||e.Kind=="review")).OrderByDescending(e=>e.CreatedAt).ThenByDescending(e=>e.Id));}));
        }
        api.MapGet("/reviews/pending",(HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>{var patient=c.Request.Query["patientId"].ToString();if(patient.Length>0)s.Parent(t,o,patient);var counts=t.WarningCounts(o);return s.Page(c,t,t.All<Procedure>(o).Where(p=>p.Review.Pending&&(patient.Length==0||p.PatientId==patient)).OrderBy(p=>p.Review.RequestedAt).ThenBy(p=>p.Id).Select(p=>View(t,o,p,s,counts)));}));
    }
    private static void Write(IStoreTransaction t,string owner,Procedure p,ProcedureInput input,ClinicalService s,bool creating=false)
    {
        s.Category(t,owner,input.ProcedureCategoryId,"procedure",p.ProcedureCategoryId);Rules.Teeth(input.Scope,input.SelectedTeeth);
        Rules.Require(!string.IsNullOrWhiteSpace(input.AppointmentId)||!creating&&p.AppointmentId==null,"appointment_required","Yeni işlemi bir randevunun içinden ekleyin. Randevu bağlantısı kaldırılamaz.");
        if(input.AppointmentId!=null)
        {
            var a=t.Need<Appointment>(owner,input.AppointmentId);Rules.Require(a.PatientId==p.PatientId,"patient_mismatch","Randevu aynı hastaya ait olmalıdır.");
            if(creating||p.AppointmentId!=a.Id)Rules.Require(a.Status is not ("cancelled" or "noShow"),"appointment_unavailable","İptal edilen veya gelinmeyen randevuya işlem eklenemez.",409);
            if(creating||ProcedureSchedule.FollowsAppointment(p))p.PlannedDate=Rules.LocalDate(a.StartAt).ToString("yyyy-MM-dd");
        }
        p.AppointmentId=input.AppointmentId;p.ProcedureCategoryId=input.ProcedureCategoryId;p.Scope=input.Scope;p.SelectedTeeth=input.SelectedTeeth.Order().ToArray();p.ClinicalNotes=Rules.Optional(input.ClinicalNotes,4000);
    }
}
