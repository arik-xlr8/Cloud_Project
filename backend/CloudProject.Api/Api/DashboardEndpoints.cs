namespace ToothFairy;
public static class DashboardEndpoints
{
    public static void MapDashboard(this WebApplication app)
    {
        var api=app.MapGroup("/api/v1");
        api.MapGet("/dashboard",(HttpContext c,ClinicalService s,SchedulingService schedule)=>s.Read(c,(t,o)=>
        {
            var today=Rules.LocalDate(s.Now);var from=new DateOnly(today.Year,today.Month,1);var end=from.AddMonths(1);var patients=t.All<Patient>(o);var appointments=t.All<Appointment>(o);var procedures=t.All<Procedure>(o);var counts=t.WarningCounts(o);var links=AppointmentEndpoints.ProcedureLinks(t,o);
            var todays=appointments.Where(a=>a.Status!="cancelled"&&Rules.LocalDate(a.StartAt)==today).ToList();var pending=procedures.Where(p=>p.Review.Pending).ToList();
            return new{generatedAt=s.Now,timeZone="Europe/Istanbul",activePatientCount=patients.Count(p=>p.ArchivedAt==null&&p.TreatmentStatus=="active"),todayAppointmentCount=todays.Count,todayStatusCounts=todays.GroupBy(a=>a.Status).ToDictionary(g=>g.Key,g=>g.Count()),completedProcedureCount=procedures.Count(p=>p.Status=="completed"&&p.CompletedAt!=null&&Rules.LocalDate(p.CompletedAt.Value)>=from&&Rules.LocalDate(p.CompletedAt.Value)<end),completedProcedurePeriod=new{fromDate=from.ToString("yyyy-MM-dd"),toDate=end.AddDays(-1).ToString("yyyy-MM-dd")},pendingReviewCount=pending.Count,upcomingAppointments=appointments.Where(a=>a.Status=="planned"&&a.StartAt>s.Now).OrderBy(a=>a.StartAt).Take(5).Select(a=>AppointmentEndpoints.AppointmentView(t,o,a,s,counts,links)).ToList(),pendingReviews=pending.OrderBy(p=>p.Review.RequestedAt).Take(5).Select(p=>ProcedureEndpoints.View(t,o,p,s,counts)).ToList(),upcomingReminders=schedule.Effective(t,o).Take(5).Select(r=>schedule.View(t,o,r)).ToList()};
        }));
    }
}
