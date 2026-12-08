namespace ToothFairy;

public static class ProcedureSchedule
{
    public static bool FollowsAppointment(Procedure procedure)=>procedure.Status is "planned" or "inProgress";
    public static string Date(IStoreTransaction t,string owner,Procedure procedure)=>
        FollowsAppointment(procedure)&&procedure.AppointmentId is { } id
            ? Rules.LocalDate(t.Need<Appointment>(owner,id).StartAt).ToString("yyyy-MM-dd")
            : procedure.PlannedDate;

    // Update pending records in the appointment transaction, including their ETags.
    // Completed/cancelled records retain their historical date and completion time.
    public static void Reschedule(IStoreTransaction t,string owner,Appointment appointment,DateTimeOffset now)
    {
        var date=Rules.LocalDate(appointment.StartAt).ToString("yyyy-MM-dd");
        foreach(var procedure in t.All<Procedure>(owner).Where(p=>p.AppointmentId==appointment.Id&&FollowsAppointment(p)))
        {
            if(procedure.PlannedDate==date)continue;
            procedure.PlannedDate=date;t.Put(owner,procedure,now);
        }
    }
}
