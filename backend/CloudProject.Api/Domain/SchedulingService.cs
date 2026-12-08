namespace ToothFairy;
public sealed record ReminderCandidate(string Id,string Kind,string SourceType,string SourceId,string? PatientId,DateTimeOffset DueAt,string Label);
public sealed class SchedulingService(TimeProvider clock)
{
    public DateTimeOffset Now=>clock.GetUtcNow();
    public void ValidateSlot(IStoreTransaction t,string owner,Appointment appointment,bool mustBeFuture)
    {
        Rules.Require(appointment.DurationMinutes is >=5 and <=240&&appointment.DurationMinutes%5==0,"invalid_duration","Randevu süresi 5–240 dakika ve 5'in katı olmalıdır.");
        appointment.EndAt=appointment.StartAt.AddMinutes(appointment.DurationMinutes);
        AppointmentReminders.Validate(appointment);
        if(appointment.Status!="planned")return;
        Rules.Require(!mustBeFuture||appointment.StartAt>Now,"past_appointment","Gelecekte bir randevu saati seçin.",409);
        Rules.Require(!t.Calendar(owner,appointment.StartAt,appointment.EndAt).Any(a=>a.Id!=appointment.Id&&a.Status=="planned"),"appointment_overlap","Bu saat aralığında başka bir randevunuz var.",409);
    }
    public List<ReminderCandidate> Candidates(IStoreTransaction t,string owner)
    {
        var list=new List<ReminderCandidate>();
        void Add(string kind,string sourceType,string id,string revision,string? patient,DateTimeOffset due,string label)=>list.Add(new ReminderCandidate(IdentityService.Hash($"{sourceType}:{id}:{revision}:{kind}"),kind,sourceType,id,patient,due,label));
        foreach(var a in t.All<Appointment>(owner).Where(a=>a.Status=="planned"))
        {
            if(Now>=a.EndAt)Add("appointmentOverdue","appointment",a.Id,a.ScheduleRevision.ToString(),a.PatientId,a.EndAt,"Randevu durumu güncellenmeli");
            else if(AppointmentReminders.Eligible(a,Now) is { } reminder)
                Add("appointmentUpcoming","appointment",a.Id,$"{a.ScheduleRevision}:{reminder.Key}",a.PatientId,a.StartAt,reminder.Label);
        }
        var procedures=t.All<Procedure>(owner);
        foreach(var p in procedures.Where(p=>p.Review.Pending))Add("supervisorReview","procedure",p.Id,p.Review.CycleId!,p.PatientId,p.Review.RequestedAt!.Value,"Hoca kontrolü bekliyor");
        return list.OrderBy(x=>x.DueAt).ThenBy(x=>x.Id).ToList();
    }
    public void Refresh(IStoreTransaction t,string owner)
    {
        foreach(var candidate in Candidates(t,owner))if(t.Get<ReminderState>(owner,candidate.Id)==null)t.Put(owner,new ReminderState{Id=candidate.Id},Now);
    }
    public object View(IStoreTransaction t,string owner,ReminderCandidate candidate)
    {
        var state=t.Get<ReminderState>(owner,candidate.Id)??new ReminderState{Id=candidate.Id};
        return new{id=candidate.Id,state.Etag,state.CreatedAt,state.UpdatedAt,candidate.Kind,candidate.SourceType,candidate.SourceId,candidate.PatientId,candidate.DueAt,candidate.Label,isRead=state.ReadAt!=null,isDismissed=state.DismissedAt!=null};
    }
    public List<ReminderCandidate> Effective(IStoreTransaction t,string owner,string filter="all")=>Candidates(t,owner).Where(r=>{var state=t.Get<ReminderState>(owner,r.Id);return filter=="dismissed"?state?.DismissedAt!=null:state?.DismissedAt==null&&(filter!="unread"||state?.ReadAt==null);}).ToList();
}
