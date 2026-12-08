using SkiaSharp;
using ToothFairy;
using Microsoft.AspNetCore.DataProtection;

public sealed class DemoMarker : Document { public string[] SeedIds {get;set;}=[]; }
public static class DemoData
{
    public static byte[] Image()
    {
        using var surface=SKSurface.Create(new SKImageInfo(800,500));var c=surface.Canvas;c.Clear(new SKColor(237,247,245));
        using var paint=new SKPaint{Color=new SKColor(204,251,241),IsAntialias=true};c.DrawCircle(400,250,180,paint);
        using var tooth=SKPath.ParseSvgPathData("M -70 -90 C -125 -135 -150 -40 -125 20 C -110 75 -90 135 -60 140 C -35 142 -45 40 0 40 C 45 40 35 142 60 140 C 90 135 110 75 125 20 C 150 -40 125 -135 70 -90 C 40 -70 -40 -70 -70 -90 Z");
        c.Translate(400,225);paint.Color=SKColors.White;c.DrawPath(tooth,paint);paint.Color=new SKColor(13,148,136);paint.Style=SKPaintStyle.Stroke;paint.StrokeWidth=7;c.DrawPath(tooth,paint);
        using var image=surface.Snapshot();using var encoded=image.Encode(SKEncodedImageFormat.Png,100);return encoded.ToArray();
    }
    public static bool Seed(string directory,string username)
    {
        var store=new LocalStore(Path.Combine(directory,"tooth-fairy.db"));var now=DateTimeOffset.UtcNow;var clock=TimeProvider.System;var service=new ClinicalService(store,clock,DataProtectionProvider.Create("ToothFairy.Local.Demo"));
        var result=store.Write(t=>
        {
            var user=t.All<User>(StoreTransaction.Identity).SingleOrDefault(u=>u.NormalizedUsername==Rules.Username(username)&&u.Role=="Orthodontist")??throw new InvalidOperationException("Ortodontist hesabı bulunamadı.");var owner=user.Id;
            if(t.Get<DemoMarker>(owner,"demo-data")!=null)return (Created:false,Attachments:new List<Attachment>());
            Rules.Require(t.All<Patient>(owner).Count==0,"workspace_not_empty","Demo başlatma yalnızca boş çalışma alanında kullanılabilir.",409);service.Initialize(t,owner);var ids=new List<string>();var attachments=new List<Attachment>();
            var names=new[]{"Demo Hasta 001","Demo Hasta 002","Demo Hasta 003","Demo Hasta 004","Demo Hasta 005","Demo Hasta 006"};
            var warningCounts=new[]{0,1,2,3,6,8};var patients=new List<Patient>();
            for(var i=0;i<names.Length;i++)
            {
                var p=new Patient{DisplayName=names[i],SearchName=Rules.Normalize(names[i]),TreatmentStartDate=Rules.LocalDate(now).AddMonths(-6).ToString("yyyy-MM-dd"),TreatmentCategoryId=$"category:treatment:{i%4}",TreatmentStatus=i==5?"onHold":"active",ClinicalNotes="Tamamen sentetik akademik gösterim kaydı. Gerçek hasta verisi içermez."};t.Put(owner,p,now.AddDays(-30+i));ids.Add(p.Id);patients.Add(p);
                for(var w=0;w<warningCounts[i];w++){var warning=new PatientWarning{PatientId=p.Id,Category=ClinicalService.WarningCodes[w%7],Note="Sentetik izlem notu."};t.Put(owner,warning,now.AddDays(-7).AddMinutes(w));ids.Add(warning.Id);}
            }
            var withdrawn=new PatientWarning{PatientId=patients[3].Id,Category="other",CustomReason="Sentetik örnek",Note="Geçmiş kaydı örneği",Status="withdrawn",WithdrawnAt=now.AddDays(-1),WithdrawalReason="Gösterim için geri çekilen kayıt"};t.Put(owner,withdrawn,now.AddDays(-4));ids.Add(withdrawn.Id);
            var first=now.AddMinutes(45);first=new DateTimeOffset(first.Year,first.Month,first.Day,first.Hour,first.Minute/5*5,0,TimeSpan.Zero);
            for(var i=0;i<8;i++)
            {
                var start=i<5?first.AddMinutes(i*45):now.AddDays(-i+4);var a=new Appointment{PatientId=patients[i%6].Id,StartAt=start,EndAt=start.AddMinutes(30),DurationMinutes=30,Purpose=i%2==0?"Ortodontik kontrol":"Şeffaf plak kontrolü",Notes="Sentetik randevu örneği",Status=i==5?"completed":i==6?"noShow":"planned"};t.Put(owner,a,now.AddDays(-10));ids.Add(a.Id);
            }
            for(var i=0;i<12;i++)
            {
                var completed=i<5;var patientId=patients[i%6].Id;
                var visit=completed?null:t.All<Appointment>(owner).FirstOrDefault(a=>a.PatientId==patientId&&a.Status=="planned");
                if(visit==null)
                {
                    var start=completed?now.AddDays(i-6):first.AddDays(1).AddMinutes(i*45);
                    visit=new Appointment{PatientId=patientId,StartAt=start,EndAt=start.AddMinutes(30),DurationMinutes=30,Purpose="Ortodontik kontrol",Status=completed?"completed":"planned",ReminderOffsetsMinutes=[]};
                    t.Put(owner,visit,now.AddDays(-10));ids.Add(visit.Id);
                }
                var p=new Procedure{PatientId=patientId,AppointmentId=visit.Id,ProcedureCategoryId=$"category:procedure:{(i<3?1:i<5?4:i%14)}",Scope=i%3==0?"wholeMouth":"selectedTeeth",SelectedTeeth=i%3==0?[]:[11,21,36],PlannedDate=Rules.LocalDate(visit.StartAt).ToString("yyyy-MM-dd"),Status=completed?"completed":i==7?"inProgress":"planned",CompletedAt=completed?visit.StartAt.AddMinutes(20):null,ClinicalNotes="Sentetik işlem kaydı"};
                if(i is 5 or 6 or 7){p.Review=new Review{Pending=true,CycleId=Guid.NewGuid().ToString(),RequestedAt=now.AddDays(-2).AddHours(i)};var e=new ClinicalEvent{PatientId=p.PatientId,ProcedureId=p.Id,Kind="review",Action="requested",CycleId=p.Review.CycleId};t.Put(owner,e,p.Review.RequestedAt.Value);ids.Add(e.Id);}
                t.Put(owner,p,now.AddDays(-10));ids.Add(p.Id);
            }
            var image=Image();
            for(var i=0;i<3;i++){var a=new Attachment{PatientId=patients[0].Id,Category=i==0?"before":i==1?"after":"other",ContentType="image/png",SizeBytes=image.Length,Status="processing"};t.Put(owner,a,now);ids.Add(a.Id);attachments.Add(a);}
            t.Put(owner,new DemoMarker{Id="demo-data",SeedIds=ids.ToArray()},now);t.Advance(owner,now);return(Created:true,Attachments:attachments);
        });
        if(result.Created)
        {
            var storage=new LocalAttachmentStorage(directory);var image=Image();var thumb=new LocalImageProcessor().Thumbnail(image,"image/png");
            foreach(var a in result.Attachments){storage.Write(a.Id,image,thumb,CancellationToken.None).GetAwaiter().GetResult();store.Write(t=>{var u=t.All<User>(StoreTransaction.Identity).Single(u=>u.NormalizedUsername==Rules.Username(username));a.Status="ready";t.Put(u.Id,a,now);return 0;});}
        }
        return result.Created;
    }
    public static void Reset(string directory,string username)
    {
        var store=new LocalStore(Path.Combine(directory,"tooth-fairy.db"));var removed=store.Write(t=>
        {
            var user=t.All<User>(StoreTransaction.Identity).Single(u=>u.NormalizedUsername==Rules.Username(username)&&u.Role=="Orthodontist");var marker=t.Need<DemoMarker>(user.Id,"demo-data");var allowed=marker.SeedIds.ToHashSet();
            // Quota rows and historical reminder states are legacy data and are never deleted by reset.
            var clinical=t.All<Patient>(user.Id).Cast<Document>().Concat(t.All<Appointment>(user.Id)).Concat(t.All<Procedure>(user.Id)).Concat(t.All<PatientWarning>(user.Id)).Concat(t.All<ClinicalEvent>(user.Id)).Concat(t.All<Quota>(user.Id)).Concat(t.All<Attachment>(user.Id)).ToList();
            Rules.Require(clinical.All(x=>allowed.Contains(x.Id)),"demo_modified","Yeni kayıtlar eklendiği için otomatik demo sıfırlaması reddedildi. Kayıtlar korunmuştur.",409);
            var images=t.All<Attachment>(user.Id).Select(a=>a.Id).ToArray();t.DeleteExpired<Patient>(user.Id,p=>allowed.Contains(p.Id));t.DeleteExpired<Appointment>(user.Id,p=>allowed.Contains(p.Id));t.DeleteExpired<Procedure>(user.Id,p=>allowed.Contains(p.Id));t.DeleteExpired<PatientWarning>(user.Id,p=>allowed.Contains(p.Id));t.DeleteExpired<ClinicalEvent>(user.Id,p=>allowed.Contains(p.Id));t.DeleteExpired<Attachment>(user.Id,p=>allowed.Contains(p.Id));t.DeleteExpired<DemoMarker>(user.Id,_=>true);t.DeleteExpired<CommandReceipt>(user.Id,_=>true);t.Advance(user.Id,DateTimeOffset.UtcNow);return images;
        });
        var storage=new LocalAttachmentStorage(directory);foreach(var id in removed)storage.Delete(id);
    }
}
