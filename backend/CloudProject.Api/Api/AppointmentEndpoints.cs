namespace ToothFairy;
public sealed record AppointmentInput(string PatientId,string StartAt,int DurationMinutes,string Purpose,string? Notes,int[] ReminderOffsetsMinutes,string? SameDayReminderTime=null,string? CustomReminderAt=null);
public sealed record AppointmentStatusInput(string Status,string? StartAt,int? DurationMinutes);
public sealed record ReminderStateInput(bool? IsRead,bool? Dismiss);
public static class AppointmentEndpoints
{
    public sealed record LinkedProcedure(string Id,string ProcedureCategoryId,string Name,string Scope,int[] SelectedTeeth,string Status,bool ReviewPending);
    public static Dictionary<string,LinkedProcedure[]> ProcedureLinks(IStoreTransaction t,string owner)
    {
        var names=t.All<Category>(owner).Where(c=>c.Kind=="procedure").ToDictionary(c=>c.Id,c=>c.Name);
        return t.All<Procedure>(owner).Where(p=>p.AppointmentId!=null).GroupBy(p=>p.AppointmentId!)
            .ToDictionary(g=>g.Key,g=>g.OrderBy(p=>p.PlannedDate).ThenBy(p=>p.Id)
                .Select(p=>new LinkedProcedure(p.Id,p.ProcedureCategoryId,names.GetValueOrDefault(p.ProcedureCategoryId,"İşlem"),p.Scope,p.SelectedTeeth,p.Status,p.Review.Pending)).ToArray());
    }
    public static object AppointmentView(IStoreTransaction t,string owner,Appointment a,ClinicalService s,Dictionary<string,int>? counts=null,Dictionary<string,LinkedProcedure[]>? links=null)=>ClinicalService.Extend(a,new{patient=s.PatientView(t,owner,t.Need<Patient>(owner,a.PatientId),counts,true),linkedProcedures=(links??ProcedureLinks(t,owner)).GetValueOrDefault(a.Id,[])});
    public static void MapAppointments(this WebApplication app)
    {
        var api=app.MapGroup("/api/v1");
        api.MapGet("/appointments",(HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>
        {
            var q=c.Request.Query;var from=Rules.Instant(q["from"].ToString());var to=Rules.Instant(q["to"].ToString());Rules.Require(to>from&&(to-from).TotalDays<=93,"invalid_range","En fazla 93 günlük geçerli bir aralık seçin.");
            if(q["patientId"].Count>0)s.Parent(t,o,q["patientId"]!);var counts=t.WarningCounts(o);var links=ProcedureLinks(t,o);
            return s.Page(c,t,t.Calendar(o,from,to).Where(a=>(q["status"].Count==0||a.Status==q["status"])&&(q["patientId"].Count==0||a.PatientId==q["patientId"])).OrderBy(a=>a.StartAt).ThenBy(a=>a.Id).Select(a=>AppointmentView(t,o,a,s,counts,links)));
        }));
        api.MapGet("/appointments/{id}",(string id,HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>AppointmentView(t,o,t.Need<Appointment>(o,id),s)));
        api.MapGet("/patients/{id}/appointments",(string id,HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>{s.Parent(t,o,id);var counts=t.WarningCounts(o);var links=ProcedureLinks(t,o);return s.Page(c,t,t.PatientChildren<Appointment>(o,id).OrderByDescending(a=>a.StartAt).ThenBy(a=>a.Id).Select(a=>AppointmentView(t,o,a,s,counts,links)));}));
        api.MapPost("/appointments",(AppointmentInput input,HttpContext c,ClinicalService s,SchedulingService schedule)=>
        {
            var a=s.Command(c,"appointment.create",input,(t,o)=>{s.Parent(t,o,input.PatientId,true);var row=new Appointment();Write(t,o,row,input,schedule,true);t.Put(o,row,s.Now);return row;},(t,o,row)=>AppointmentView(t,o,row,s));return Results.Created("/api/v1/appointments",a);
        });
        api.MapPut("/appointments/{id}",(string id,AppointmentInput input,HttpContext c,ClinicalService s,SchedulingService schedule)=>s.Command(c,$"appointment.edit:{id}",input,(t,o)=>
        {
            var a=t.Need<Appointment>(o,id);Rules.Match(a,c.Etag());s.Parent(t,o,input.PatientId,a.PatientId!=input.PatientId);
            Rules.Require(a.PatientId==input.PatientId||!t.All<Procedure>(o).Any(p=>p.AppointmentId==id),"appointment_linked","İşlem bağlı randevunun hastası değiştirilemez.",409);
            Write(t,o,a,input,schedule,false);t.Put(o,a,s.Now);ProcedureSchedule.Reschedule(t,o,a,s.Now);return a;
        },(t,o,a)=>AppointmentView(t,o,a,s)));
        api.MapPost("/appointments/{id}/status",(string id,AppointmentStatusInput input,HttpContext c,ClinicalService s,SchedulingService schedule)=>s.Command(c,$"appointment.status:{id}",input,(t,o)=>
        {
            var a=t.Need<Appointment>(o,id);Rules.Match(a,c.Etag());Rules.Require(input.Status is "planned" or "completed" or "cancelled" or "noShow");
            Rules.Require(input.Status!="completed"||s.Now>=a.StartAt,"invalid_status_transition","Randevu başlamadan tamamlanamaz.",409);Rules.Require(input.Status!="noShow"||s.Now>=a.EndAt,"invalid_status_transition","Randevu bitmeden Gelmedi seçilemez.",409);
            Rules.Require(input.Status=="planned"||(input.StartAt==null&&input.DurationMinutes==null));
            if(input.Status=="planned"){if(input.StartAt!=null)a.StartAt=Rules.Instant(input.StartAt);if(input.DurationMinutes!=null)a.DurationMinutes=input.DurationMinutes.Value;}
            if(a.Status!=input.Status||input.StartAt!=null||input.DurationMinutes!=null)a.ScheduleRevision++;
            a.Status=input.Status;schedule.ValidateSlot(t,o,a,input.Status=="planned");t.Put(o,a,s.Now);ProcedureSchedule.Reschedule(t,o,a,s.Now);return a;
        },(t,o,a)=>AppointmentView(t,o,a,s)));
        api.MapPost("/reminders/refresh",(HttpContext c,ClinicalService s,SchedulingService schedule)=>s.Command(c,"reminders.refresh",new{},(t,o)=>{schedule.Refresh(t,o);return t.Need<Preferences>(o,"preferences");},(t,o,_)=>new{generatedAt=s.Now,unreadCount=schedule.Effective(t,o,"unread").Count}));
        api.MapGet("/reminders",(HttpContext c,ClinicalService s,SchedulingService schedule)=>s.Read(c,(t,o)=>{var filter=c.Request.Query["filter"].ToString();Rules.Require(filter is "" or "all" or "unread" or "dismissed");return s.Page(c,t,schedule.Effective(t,o,filter).Select(r=>schedule.View(t,o,r)),new{unreadCount=schedule.Effective(t,o,"unread").Count});}));
        api.MapPatch("/reminders/{id}/state",(string id,ReminderStateInput input,HttpContext c,ClinicalService s,SchedulingService schedule)=>s.Command(c,$"reminder.state:{id}",input,(t,o)=>
        {
            Rules.Require(schedule.Candidates(t,o).Any(x=>x.Id==id),"not_found","Hatırlatıcı artık etkin değil.",404);var r=t.Need<ReminderState>(o,id);Rules.Match(r,c.Etag());Rules.Require(input.Dismiss!=false&&(input.IsRead!=null||input.Dismiss==true));if(input.IsRead!=null)r.ReadAt=input.IsRead.Value?s.Now:null;if(input.Dismiss==true){r.DismissedAt=s.Now;r.ReadAt=s.Now;}t.Put(o,r,s.Now);return r;
        }));
    }
    private static void Write(IStoreTransaction t,string owner,Appointment a,AppointmentInput input,SchedulingService schedule,bool creating)
    {
        var start=Rules.Instant(input.StartAt);Rules.Offsets(input.ReminderOffsetsMinutes);var custom=input.CustomReminderAt==null?(DateTimeOffset?)null:Rules.Instant(input.CustomReminderAt);
        var changed=a.StartAt!=start||a.DurationMinutes!=input.DurationMinutes||!a.ReminderOffsetsMinutes.Order().SequenceEqual(input.ReminderOffsetsMinutes.Order())||a.SameDayReminderTime!=input.SameDayReminderTime||a.CustomReminderAt!=custom;
        if(!creating&&changed)a.ScheduleRevision++;a.PatientId=input.PatientId;a.StartAt=start;a.DurationMinutes=input.DurationMinutes;a.Purpose=Rules.Text(input.Purpose,1,120,"Randevu amacı");a.Notes=Rules.Optional(input.Notes,4000);a.ReminderOffsetsMinutes=input.ReminderOffsetsMinutes;a.SameDayReminderTime=input.SameDayReminderTime;a.CustomReminderAt=custom;schedule.ValidateSlot(t,owner,a,creating||changed);
    }
}
