using System.Security.Cryptography;

namespace ToothFairy;

public sealed class UploadIntent : Document
{
    public string OwnerId {get;set;}="";
    public string ObjectKey {get;set;}="";
    public string ContentType {get;set;}="";
    public long SizeBytes {get;set;}
    public string Sha256 {get;set;}="";
    public string Signature {get;set;}="";
    public DateTimeOffset ExpiresAt {get;set;}
    public string? SourceVersion {get;set;}
    public string? ProcessorLease {get;set;}
    public DateTimeOffset? LeaseExpiresAt {get;set;}
}
public sealed record CloudUploadInput(string Category,string? ProcedureId,string ContentType,long SizeBytes,string Sha256);
public sealed record UploadAuthorization(Attachment Attachment,UploadForm Upload,DateTimeOffset ExpiresAt);

public sealed class CloudAttachmentService(IDocumentStore store,ClinicalService clinical,ICloudObjects objects,IUploadIntentSigner signer,TimeProvider clock)
{
    public async Task<Attachment> UploadProxy(HttpContext context,string patientId)
    {
        // Compatibility route. The static client uses direct POST for the full
        // 5 MB allowance, avoiding HTTP API/Lambda binary envelope limits.
        Rules.Require(!(context.Request.ContentLength>5_000_000),"file_too_large","Görsel en fazla 5 MB olabilir.",413);
        var bytes=new byte[5_000_001];var length=0;
        while(length<bytes.Length){var read=await context.Request.Body.ReadAsync(bytes.AsMemory(length),context.RequestAborted);if(read==0)break;length+=read;}
        Rules.Require(length is >0 and <=5_000_000,"file_too_large","Görsel 1–5.000.000 bayt olmalıdır.",413);Array.Resize(ref bytes,length);
        var procedure=context.Request.Query["procedureId"].ToString();
        var auth=await Authorize(context,patientId,new CloudUploadInput(context.Request.Query["category"].ToString(),procedure.Length==0?null:procedure,context.Request.ContentType??"",length,Convert.ToBase64String(SHA256.HashData(bytes))));
        if(auth.Attachment.Status=="ready")return auth.Attachment;
        var intent=store.Read(t=>t.Need<UploadIntent>(context.Owner(),auth.Attachment.Id));await objects.UploadIncoming(intent,bytes,context.RequestAborted);return auth.Attachment;
    }
    public async Task<UploadAuthorization> Authorize(HttpContext context,string patientId,CloudUploadInput input)
    {
        Rules.Require(input.ContentType is "image/jpeg" or "image/png","unsupported_media","Yalnızca JPEG veya PNG yüklenebilir.",415);
        Rules.Require(input.SizeBytes is >0 and <=5_000_000,"file_too_large","Görsel 1–5.000.000 bayt olmalıdır.",413);
        Rules.Require(input.Category is "before" or "after" or "xray" or "other");
        var hash=new byte[32];Rules.Require(Convert.TryFromBase64String(input.Sha256,hash,out var bytes)&&bytes==32,"invalid_checksum","Dosya özeti doğrulanamadı.");
        var owner=context.Owner();
        var attachment=clinical.Command(context,$"attachment.authorize:{patientId}",input,(t,o)=>
        {
            clinical.Parent(t,o,patientId,true);
            if(!string.IsNullOrEmpty(input.ProcedureId))Rules.Require(t.Need<Procedure>(o,input.ProcedureId).PatientId==patientId,"patient_mismatch","İşlem bu hastaya ait değil.");
            var all=t.All<Attachment>(o);
            Rules.Require(all.Count(a=>a.DeletedAt==null)<100&&all.Count(a=>a.PatientId==patientId&&a.DeletedAt==null)<20,"storage_limit","Görsel kapasitesine ulaşıldı. Önce kullanılmayan görselleri kaldırın.",409);
            Rules.Require(all.Count(a=>Rules.LocalDate(a.CreatedAt)==Rules.LocalDate(clock.GetUtcNow()))<50,"upload_limit","Günlük görsel yükleme sınırına ulaşıldı.",429);
            var row=new Attachment{PatientId=patientId,ProcedureId=input.ProcedureId,Category=input.Category,ContentType=input.ContentType,SizeBytes=input.SizeBytes,ProcessingProvider="aws"};
            t.Put(o,row,clock.GetUtcNow());
            t.Put(o,new UploadIntent{Id=row.Id,OwnerId=o,ObjectKey=$"incoming/{o}/{row.Id}/{Guid.NewGuid():N}",ContentType=input.ContentType,SizeBytes=input.SizeBytes,Sha256=input.Sha256,ExpiresAt=clock.GetUtcNow().AddMinutes(5)},clock.GetUtcNow());return row;
        });
        var intent=store.Read(t=>t.Need<UploadIntent>(owner,attachment.Id));
        if(attachment.Status=="ready"&&attachment.DeletedAt==null)return new UploadAuthorization(attachment,new UploadForm("",[]),intent.ExpiresAt);
        Rules.Require(intent.ExpiresAt>clock.GetUtcNow()&&attachment.Status=="processing"&&attachment.DeletedAt==null,"upload_expired","Yükleme süresi doldu. Yeni bir yükleme başlatın.",409);
        intent.Signature=await signer.Sign(intent,context.RequestAborted);
        store.Write(t=>{var row=t.Need<UploadIntent>(owner,intent.Id);row.Signature=intent.Signature;t.Put(owner,row,clock.GetUtcNow());return 0;});
        return new UploadAuthorization(attachment,await objects.Authorize(intent,context.RequestAborted),intent.ExpiresAt);
    }
    public async Task<string> Link(HttpContext context,string id,string variant)
    {
        Rules.Require(variant is "thumbnail" or "original");
        var row=store.Read(t=>{var a=t.Need<Attachment>(context.Owner(),id);clinical.Parent(t,context.Owner(),a.PatientId);Rules.Require(a.Status=="ready"&&a.DeletedAt==null,"image_not_ready","Görsel hazır değil veya kaldırılmış.",404);return a;});
        var prefix=variant=="original"?"originals":"thumbnails";var version=variant=="original"?row.OriginalVersion:row.ThumbnailVersion;
        Rules.Require(version!=null,"image_not_ready","Görsel hazır değil.",404);
        return await objects.Link($"{prefix}/{context.Owner()}/{id}/image",version!,context.RequestAborted);
    }
    public async Task<Attachment> Delete(HttpContext context,string id)
    {
        var owner=context.Owner();var a=clinical.Command(context,$"attachment.delete:{id}",new{},(t,o)=>{var row=t.Need<Attachment>(o,id);Rules.Match(row,context.Etag());row.Status="deleting";row.DeletedAt=clock.GetUtcNow();t.Put(o,row,clock.GetUtcNow());return row;});
        if(a.Status=="deleted")return a;
        await Cleanup(owner,id,context.RequestAborted);
        return store.Write(t=>{var row=t.Need<Attachment>(owner,id);row.Status="deleted";t.Put(owner,row,clock.GetUtcNow());t.Advance(owner,clock.GetUtcNow());return row;});
    }
    public async Task Cleanup(string owner,string id,CancellationToken cancellation=default)
    {foreach(var prefix in new[]{"incoming","originals","thumbnails"})await objects.DeletePrefix($"{prefix}/{owner}/{id}/",cancellation);}
    public Attachment Reconcile(HttpContext context,string id)=>clinical.Command(context,$"attachment.reconcile:{id}",new{},(t,o)=>
    {
        var row=t.Need<Attachment>(o,id);Rules.Match(row,context.Etag());var intent=t.Need<UploadIntent>(o,id);
        if(row.Status=="processing"&&intent.ExpiresAt<clock.GetUtcNow().AddHours(-1)&&!(intent.LeaseExpiresAt>clock.GetUtcNow())){row.Status="failed";row.ErrorCode="processing_interrupted";t.Put(o,row,clock.GetUtcNow());}return row;
    });
}

public sealed class CloudImageProcessor(IDocumentStore store,ICloudObjects objects,IUploadIntentSigner signer,IAttachmentProcessor images,TimeProvider clock,CloudOptions options)
{
    public async Task Process(string bucket,string key,string version,CancellationToken cancellation=default)
    {
        var parts=key.Split('/');
        if(bucket!=options.BucketName||parts.Length!=4||parts[0]!="incoming"||!Guid.TryParse(parts[1],out _)||!Guid.TryParse(parts[2],out _)||!Guid.TryParse(parts[3],out _)||string.IsNullOrEmpty(version))return;
        var owner=parts[1];var id=parts[2];var lease=Guid.NewGuid().ToString("N");
        var intent=store.Write(t=>
        {
            var a=t.Get<Attachment>(owner,id);var i=t.Get<UploadIntent>(owner,id);
            if(a==null||i==null||i.ObjectKey!=key||a.DeletedAt!=null||a.Status!="processing"||(i.SourceVersion!=null&&i.SourceVersion!=version))return null;
            Rules.Require(!(i.LeaseExpiresAt>clock.GetUtcNow()),"processing_busy","İşlem sürüyor.",503);
            i.SourceVersion=version;i.ProcessorLease=lease;i.LeaseExpiresAt=clock.GetUtcNow().AddMinutes(2);t.Put(owner,i,clock.GetUtcNow());return i;
        });
        if(intent==null)
        {
            var row=store.Read(t=>t.Get<Attachment>(owner,id));
            if(row?.DeletedAt!=null)foreach(var prefix in new[]{"incoming","originals","thumbnails"})await objects.DeletePrefix($"{prefix}/{owner}/{id}/",cancellation);
            else if(row?.Status!="processing")await objects.DeletePrefix($"incoming/{owner}/{id}/",cancellation);
            return;
        }
        try
        {
            var source=await objects.Read(key,version,cancellation);
            Rules.Require(source.Bytes.LongLength==intent.SizeBytes&&source.ContentType==intent.ContentType&&source.ModifiedAt<=intent.ExpiresAt&&await signer.Verify(intent,source.Signature,cancellation),"invalid_upload","Görsel yükleme doğrulanamadı.");
            Rules.Require(CryptographicOperations.FixedTimeEquals(SHA256.HashData(source.Bytes),Convert.FromBase64String(intent.Sha256)),"invalid_checksum","Dosya özeti uyuşmuyor.");
            var thumbnail=images.Thumbnail(source.Bytes,source.ContentType);
            var originalVersion=await objects.Write($"originals/{owner}/{id}/image",source.Bytes,source.ContentType,cancellation);
            var thumbnailVersion=await objects.Write($"thumbnails/{owner}/{id}/image",thumbnail,"image/jpeg",cancellation);
            var deleted=store.Write(t=>
            {
                var row=t.Need<Attachment>(owner,id);var current=t.Need<UploadIntent>(owner,id);
                Rules.Require(current.ProcessorLease==lease&&current.LeaseExpiresAt>clock.GetUtcNow(),"processing_fenced","İşlem yeniden denenmeli.",503);
                current.ProcessorLease=null;current.LeaseExpiresAt=null;t.Put(owner,current,clock.GetUtcNow());
                if(row.DeletedAt!=null)return true;
                Rules.Require(row.Status=="processing","processing_fenced","İşlem yeniden denenmeli.",503);
                row.Status="ready";row.OriginalVersion=originalVersion;row.ThumbnailVersion=thumbnailVersion;t.Put(owner,row,clock.GetUtcNow());t.Advance(owner,clock.GetUtcNow());return false;
            });
            if(deleted)foreach(var prefix in new[]{"originals","thumbnails"})await objects.DeletePrefix($"{prefix}/{owner}/{id}/",cancellation);
            await objects.DeletePrefix($"incoming/{owner}/{id}/",cancellation);
        }
        catch(DomainException e) when(e.Status!=503)
        {
            var ownLease=store.Write(t=>{var row=t.Need<Attachment>(owner,id);var current=t.Need<UploadIntent>(owner,id);if(current.ProcessorLease!=lease)return false;current.ProcessorLease=null;current.LeaseExpiresAt=null;t.Put(owner,current,clock.GetUtcNow());if(row.DeletedAt==null&&row.Status=="processing"){row.Status="rejected";row.ErrorCode=e.Code;t.Put(owner,row,clock.GetUtcNow());t.Advance(owner,clock.GetUtcNow());}return true;});
            if(ownLease)foreach(var prefix in new[]{"incoming","originals","thumbnails"})await objects.DeletePrefix($"{prefix}/{owner}/{id}/",cancellation);
        }
        catch
        {
            store.Write(t=>{var current=t.Need<UploadIntent>(owner,id);if(current.ProcessorLease==lease){current.ProcessorLease=null;current.LeaseExpiresAt=null;t.Put(owner,current,clock.GetUtcNow());}return 0;});
            throw;
        }
    }
}
