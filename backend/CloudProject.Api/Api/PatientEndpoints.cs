using System.Net.Mail;
namespace ToothFairy;
public sealed record PatientInput(string DisplayName,string TreatmentStartDate,string TreatmentCategoryId,string TreatmentStatus,string? ClinicalNotes,Contact? Contact);
public sealed record CategoryInput(string Kind,string Name);
public sealed record NameInput(string Name);
public sealed record PreferenceInput(int[] DefaultReminderOffsetsMinutes);
public sealed record WarningInput(string Category,string? CustomReason,string? Note);
public sealed record WithdrawalInput(string? Reason);
public sealed record CountsInput(string[] PatientIds);
public static class PatientEndpoints
{
    public static void MapPatients(this WebApplication app)
    {
        var api=app.MapGroup("/api/v1");
        api.MapPost("/preferences/initialize",(HttpContext c,ClinicalService s)=>s.Command(c,"preferences.initialize",new{},s.Initialize));
        api.MapGet("/preferences",(HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>t.Need<Preferences>(o,"preferences")));
        api.MapPut("/preferences",(PreferenceInput input,HttpContext c,ClinicalService s)=>s.Command(c,"preferences.edit",input,(t,o)=>{var p=t.Need<Preferences>(o,"preferences");Rules.Match(p,c.Etag());Rules.Offsets(input.DefaultReminderOffsetsMinutes);p.DefaultReminderOffsetsMinutes=input.DefaultReminderOffsetsMinutes;t.Put(o,p,s.Now);return p;}));
        api.MapGet("/categories",(HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>s.Page(c,t,t.All<Category>(o).Where(x=>(c.Request.Query["kind"].Count==0||x.Kind==c.Request.Query["kind"])&&(c.Request.Query["includeArchived"]=="true"||x.ArchivedAt==null)).OrderBy(x=>x.Kind).ThenBy(x=>x.IsSystem?0:1).ThenBy(x=>x.CreatedAt))));
        api.MapPost("/categories",(CategoryInput input,HttpContext c,ClinicalService s)=>{var result=s.Command(c,"category.create",input,(t,o)=>{Rules.Require(input.Kind is "treatment" or "procedure");var name=Rules.Text(input.Name,1,80,"Kategori adı");UniqueCategory(t,o,input.Kind,name);var cat=new Category{Kind=input.Kind,Name=name};t.Put(o,cat,s.Now);return cat;});return Results.Created($"/api/v1/categories/{result.Id}",result);});
        api.MapPut("/categories/{id}",(string id,NameInput input,HttpContext c,ClinicalService s)=>s.Command(c,$"category.edit:{id}",input,(t,o)=>{var cat=t.Need<Category>(o,id);Rules.Match(cat,c.Etag());var name=Rules.Text(input.Name,1,80,"Kategori adı");if(cat.ArchivedAt==null)UniqueCategory(t,o,cat.Kind,name,id);cat.Name=name;t.Put(o,cat,s.Now);return cat;}));
        foreach(var command in new[]{"archive","restore"})
        {
            var action=command;
            api.MapPost($"/categories/{{id}}/{action}",(string id,HttpContext c,ClinicalService s)=>s.Command(c,$"category.{action}:{id}",new{},(t,o)=>{var cat=t.Need<Category>(o,id);Rules.Match(cat,c.Etag());Rules.Require(!cat.IsFallback||action=="restore","fallback_category","Diğer kategorisi arşivlenemez.",409);if(action=="restore")UniqueCategory(t,o,cat.Kind,cat.Name,id);cat.ArchivedAt=action=="archive"?s.Now:null;t.Put(o,cat,s.Now);return cat;}));
            api.MapPost($"/patients/{{id}}/{action}",(string id,HttpContext c,ClinicalService s)=>s.Command(c,$"patient.{action}:{id}",new{},(t,o)=>{var p=s.Parent(t,o,id);Rules.Match(p,c.Etag());p.ArchivedAt=action=="archive"?s.Now:null;t.Put(o,p,s.Now);return p;},(t,o,p)=>s.PatientView(t,o,p)));
        }
        api.MapGet("/patients",(HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>
        {
            var q=c.Request.Query;var counts=t.WarningCounts(o);var search=Rules.Normalize(q["search"].ToString());var filter=q["warningFilter"].ToString();var sort=q["sort"].ToString();var direction=q["direction"].ToString();
            Rules.Require(filter is "" or "all" or "withWarnings" or "withoutWarnings"&&sort is "" or "displayName" or "activeWarningCount"&&direction is "" or "asc" or "desc");
            var rows=t.All<Patient>(o).Where(p=>p.SearchName.StartsWith(search,StringComparison.Ordinal)&&(q["archived"]=="all"||(p.ArchivedAt!=null)==(q["archived"]=="true"))&&(q["treatmentStatus"].Count==0||p.TreatmentStatus==q["treatmentStatus"])&&(q["categoryId"].Count==0||p.TreatmentCategoryId==q["categoryId"])&&(filter!="withWarnings"||counts.GetValueOrDefault(p.Id)>0)&&(filter!="withoutWarnings"||counts.GetValueOrDefault(p.Id)==0));
            var ordered=sort=="activeWarningCount"?(direction=="desc"?rows.OrderByDescending(p=>counts.GetValueOrDefault(p.Id)):rows.OrderBy(p=>counts.GetValueOrDefault(p.Id))).ThenBy(p=>p.SearchName,StringComparer.Ordinal).ThenBy(p=>p.Id):direction=="desc"?rows.OrderByDescending(p=>p.SearchName,StringComparer.Ordinal).ThenBy(p=>p.Id):rows.OrderBy(p=>p.SearchName,StringComparer.Ordinal).ThenBy(p=>p.Id);
            return s.Page(c,t,ordered.Select(p=>s.PatientView(t,o,p,counts,true)));
        }));
        api.MapPost("/patients",(PatientInput input,HttpContext c,ClinicalService s)=>{var p=s.Command(c,"patient.create",input,(t,o)=>{var row=new Patient();WritePatient(t,o,row,input,s);t.Put(o,row,s.Now);return row;},(t,o,row)=>s.PatientView(t,o,row));return Results.Created($"/api/v1/patients/{p["id"]}",p);});
        api.MapGet("/patients/{id}",(string id,HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>{var p=s.Parent(t,o,id);c.Response.Headers.ETag='"'+p.Etag+'"';return s.PatientView(t,o,p);}));
        api.MapPut("/patients/{id}",(string id,PatientInput input,HttpContext c,ClinicalService s)=>s.Command(c,$"patient.edit:{id}",input,(t,o)=>{var p=s.Parent(t,o,id,true);Rules.Match(p,c.Etag());WritePatient(t,o,p,input,s);t.Put(o,p,s.Now);return p;},(t,o,p)=>s.PatientView(t,o,p)));
        api.MapGet("/patients/{id}/timeline",(string id,HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>{s.Parent(t,o,id);var events=t.PatientChildren<ClinicalEvent>(o,id);return s.Page(c,t,events.OrderByDescending(e=>e.CreatedAt).ThenByDescending(e=>e.Id));}));
        api.MapGet("/patients/{id}/warnings",(string id,HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>{s.Parent(t,o,id);var status=c.Request.Query["status"].ToString();Rules.Require(status is "" or "all" or "active" or "withdrawn");return s.Page(c,t,t.PatientChildren<PatientWarning>(o,id).Where(w=>(status is "" or "all"||w.Status==status)).OrderByDescending(w=>w.CreatedAt).ThenByDescending(w=>w.Id),new{activeWarningCount=t.WarningCounts(o).GetValueOrDefault(id)});}));
        api.MapPost("/patients/{id}/warnings",(string id,WarningInput input,HttpContext c,ClinicalService s)=>
        {
            var result=s.Command(c,$"warning.create:{id}",input,(t,o)=>{s.Parent(t,o,id,true);Rules.Require(ClinicalService.WarningCodes.Contains(input.Category),"invalid_category","Geçerli bir uyarı kategorisi seçin.");var reason=Rules.Optional(input.CustomReason,120);Rules.Require(reason==null||input.Category=="other","invalid_reason","Özel neden yalnızca Diğer kategorisinde kullanılabilir.");var w=new PatientWarning{PatientId=id,Category=input.Category,CustomReason=reason,Note=Rules.Optional(input.Note,2000)};t.Put(o,w,s.Now);return w;},(t,o,w)=>WarningResult(t,o,w,s));return Results.Created($"/api/v1/patients/{id}/warnings",result);
        });
        api.MapPost("/patients/{id}/warnings/{warningId}/withdraw",(string id,string warningId,WithdrawalInput input,HttpContext c,ClinicalService s)=>s.Command(c,$"warning.withdraw:{warningId}",input,(t,o)=>
        {
            s.Parent(t,o,id);var w=t.Need<PatientWarning>(o,warningId);Rules.Require(w.PatientId==id,"not_found","Kayıt bulunamadı.",404);Rules.Match(w,c.Etag());var reason=Rules.Optional(input.Reason,1000);
            if(w.Status=="withdrawn"){Rules.Require(w.WithdrawalReason==reason,"warning_already_withdrawn","Uyarı daha önce geri çekilmiş; geçmiş değiştirilemez.",409);return w;}
            w.Status="withdrawn";w.WithdrawnAt=s.Now;w.WithdrawalReason=reason;t.Put(o,w,s.Now);return w;
        },(t,o,w)=>WarningResult(t,o,w,s)));
        api.MapPost("/patients/warning-counts/query",(CountsInput input,HttpContext c,ClinicalService s)=>s.Read(c,(t,o)=>
        {Rules.Require(input.PatientIds.Length is >=1 and <=100&&input.PatientIds.Distinct().Count()==input.PatientIds.Length);var owned=t.All<Patient>(o).Select(p=>p.Id).ToHashSet();Rules.Require(input.PatientIds.All(owned.Contains),"not_found","Kayıt bulunamadı.",404);var counts=t.WarningCounts(o);return new{items=input.PatientIds.Select(id=>new{patientId=id,activeWarningCount=counts.GetValueOrDefault(id)}),countsRevision=t.Revision(o),generatedAt=s.Now};}));
    }
    private static object WarningResult(IStoreTransaction t,string owner,PatientWarning warning,ClinicalService s)=>new{warning,activeWarningCount=t.WarningCounts(owner).GetValueOrDefault(warning.PatientId),countsRevision=t.Revision(owner),countStatus="ready",generatedAt=s.Now};
    private static void UniqueCategory(IStoreTransaction t,string owner,string kind,string name,string? id=null)=>Rules.Require(!t.All<Category>(owner).Any(c=>c.Id!=id&&c.Kind==kind&&c.ArchivedAt==null&&Rules.Normalize(c.Name)==Rules.Normalize(name)),"category_duplicate","Bu kategori adı zaten var.",409);
    private static void WritePatient(IStoreTransaction t,string owner,Patient p,PatientInput input,ClinicalService s)
    {
        p.DisplayName=Rules.Text(input.DisplayName,2,100,"Hasta adı");p.SearchName=Rules.Normalize(p.DisplayName);Rules.Require(Rules.Date(input.TreatmentStartDate)<=Rules.LocalDate(s.Now),"future_date","Tedavi başlangıcı gelecekte olamaz.");s.Category(t,owner,input.TreatmentCategoryId,"treatment",p.TreatmentCategoryId);
        Rules.Require(!t.All<Procedure>(owner).Any(x=>x.PatientId==p.Id&&x.CompletedAt!=null&&Rules.LocalDate(x.CompletedAt.Value)<Rules.Date(input.TreatmentStartDate)),"treatment_date_conflict","Başlangıç tarihi tamamlanmış işlemlerden sonra olamaz.",409);
        Rules.Require(input.TreatmentStatus is "active" or "onHold" or "completed");p.TreatmentStartDate=input.TreatmentStartDate;p.TreatmentCategoryId=input.TreatmentCategoryId;p.TreatmentStatus=input.TreatmentStatus;p.ClinicalNotes=Rules.Optional(input.ClinicalNotes,4000);
        if(input.Contact!=null){var phone=Rules.Optional(input.Contact.Phone,32);var email=Rules.Optional(input.Contact.Email,254);Rules.Require(email==null||MailAddress.TryCreate(email,out _),"invalid_email","E-posta biçimini kontrol edin.");p.Contact=new(phone,email);}else p.Contact=null;
    }
}
