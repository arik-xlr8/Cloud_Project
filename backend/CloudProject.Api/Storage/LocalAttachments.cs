using System.Security.Cryptography;
using SkiaSharp;
using System.Buffers.Binary;

namespace ToothFairy;
public interface IAttachmentProcessor { byte[] Thumbnail(byte[] bytes,string declaredType); }
public sealed class LocalImageProcessor : IAttachmentProcessor
{
    public byte[] Thumbnail(byte[] bytes,string declaredType)
    {
        using var data=SKData.CreateCopy(bytes);using var codec=SKCodec.Create(data);
        Rules.Require(codec!=null,"invalid_image","Görsel okunamadı.");
        var format=codec!.EncodedFormat;Rules.Require(format is SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png&&(format==SKEncodedImageFormat.Png?"image/png":"image/jpeg")==declaredType,"invalid_image","Dosyanın gerçek içeriği JPEG veya PNG olmalıdır.",415);
        if(format==SKEncodedImageFormat.Png)CheckPngChunks(bytes);
        var info=codec.Info;Rules.Require(info.Width is >0 and <=8192&&info.Height is >0 and <=8192&&(long)info.Width*info.Height<=20_000_000&&codec.FrameCount<=1,"image_limits","Görsel tek kareli, en fazla 20 milyon piksel ve 8192 piksel kenarlı olmalıdır.");
        using var bitmap=new SKBitmap(new SKImageInfo(info.Width,info.Height,SKColorType.Rgba8888,SKAlphaType.Premul));
        Rules.Require(codec.GetPixels(bitmap.Info,bitmap.GetPixels())==SKCodecResult.Success,"invalid_image","Görsel eksik veya bozuk.");
        var swap=codec.EncodedOrigin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var width=swap?info.Height:info.Width;var height=swap?info.Width:info.Height;var scale=Math.Min(1,512d/Math.Max(width,height));
        using var surface=SKSurface.Create(new SKImageInfo(Math.Max(1,(int)Math.Round(width*scale)),Math.Max(1,(int)Math.Round(height*scale)),SKColorType.Rgba8888,SKAlphaType.Opaque));
        var canvas=surface.Canvas;canvas.Clear(SKColors.White);canvas.Scale((float)scale);
        switch(codec.EncodedOrigin)
        {
            case SKEncodedOrigin.TopRight:canvas.Translate(width,0);canvas.Scale(-1,1);break;
            case SKEncodedOrigin.BottomRight:canvas.Translate(width,height);canvas.RotateDegrees(180);break;
            case SKEncodedOrigin.BottomLeft:canvas.Translate(0,height);canvas.Scale(1,-1);break;
            case SKEncodedOrigin.LeftTop:canvas.RotateDegrees(90);canvas.Scale(1,-1);break;
            case SKEncodedOrigin.RightTop:canvas.Translate(width,0);canvas.RotateDegrees(90);break;
            case SKEncodedOrigin.RightBottom:canvas.Translate(width,height);canvas.RotateDegrees(90);canvas.Scale(-1,1);break;
            case SKEncodedOrigin.LeftBottom:canvas.Translate(0,height);canvas.RotateDegrees(-90);break;
        }
        using var decoded=SKImage.FromBitmap(bitmap);canvas.DrawImage(decoded,0,0,new SKSamplingOptions(SKFilterMode.Linear,SKMipmapMode.None));
        using var snapshot=surface.Snapshot();using var encoded=snapshot.Encode(SKEncodedImageFormat.Jpeg,85);return encoded.ToArray();
    }
    private static void CheckPngChunks(byte[] bytes)
    {
        // Some native PNG codecs display only frame one; explicitly reject APNG before decoding.
        var offset=8;while(offset+12<=bytes.Length)
        {
            var size=BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset,4));Rules.Require(size<=bytes.Length-offset-12,"invalid_image","PNG dosyası bozuk.");
            var type=System.Text.Encoding.ASCII.GetString(bytes,offset+4,4);Rules.Require(type!="acTL","animated_image","Hareketli PNG desteklenmiyor.");offset+=checked((int)size)+12;if(type=="IEND")return;
        }
        throw new DomainException(400,"invalid_image","PNG dosyası eksik.");
    }
}
public interface IPrivateAttachmentStorage
{
    Task Write(string id,byte[] original,byte[] thumbnail,CancellationToken cancellation);
    Stream Read(string id,string variant);
    void Delete(string id);
    bool Complete(string id);
}
public sealed class LocalAttachmentStorage : IPrivateAttachmentStorage
{
    private readonly string root;
    public LocalAttachmentStorage(string directory){root=Path.GetFullPath(Path.Combine(directory,"attachments"));Directory.CreateDirectory(root);}
    private string Folder(string id){Rules.Require(Guid.TryParse(id,out _),"not_found","Görsel bulunamadı.",404);var path=Path.GetFullPath(Path.Combine(root,id));if(!path.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException();return path;}
    public async Task Write(string id,byte[] original,byte[] thumbnail,CancellationToken cancellation)
    {var path=Folder(id);Directory.CreateDirectory(path);await File.WriteAllBytesAsync(Path.Combine(path,"original"),original,cancellation);await File.WriteAllBytesAsync(Path.Combine(path,"thumbnail"),thumbnail,cancellation);}
    public Stream Read(string id,string variant)
    {Rules.Require(variant is "original" or "thumbnail");var path=Path.Combine(Folder(id),variant);if(!File.Exists(path))throw new DomainException(404,"image_missing","Görsel dosyası bulunamadı.");return new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);}
    public bool Complete(string id)=>File.Exists(Path.Combine(Folder(id),"original"))&&File.Exists(Path.Combine(Folder(id),"thumbnail"));
    public void Delete(string id){var folder=Folder(id);if(Directory.Exists(folder))Directory.Delete(folder,true);}
}
public sealed class AttachmentService(IDocumentStore store,ClinicalService clinical,IAttachmentProcessor processor,IPrivateAttachmentStorage storage,TimeProvider clock)
{
    private readonly SemaphoreSlim capacity=new(2,2);
    public async Task<Attachment> Upload(HttpContext context,string patientId)
    {
        Rules.Require(await capacity.WaitAsync(0,context.RequestAborted),"processing_busy","Görsel işleyici meşgul. Biraz sonra yeniden deneyin.",429);
        try
        {
            var type=context.Request.ContentType??"";Rules.Require(type is "image/jpeg" or "image/png","unsupported_media","Yalnızca JPEG ve PNG yüklenebilir.",415);
            Rules.Require(!(context.Request.ContentLength>5_000_000),"file_too_large","Görsel en fazla 5.000.000 bayt olabilir.",413);
            var owner=context.Owner();var category=context.Request.Query["category"].ToString();var procedureId=context.Request.Query["procedureId"].ToString();Rules.Require(category is "before" or "after" or "xray" or "other");
            var key=context.Request.Headers["Idempotency-Key"].ToString();Rules.Require(Guid.TryParse(key,out _),"idempotency_required","İşlem anahtarı gerekli.");
            store.Read(t=>{clinical.Parent(t,owner,patientId,true);if(procedureId.Length>0)Rules.Require(t.Need<Procedure>(owner,procedureId).PatientId==patientId,"patient_mismatch","İşlem bu hastaya ait değil.");return 0;});
            var bytes=new byte[5_000_001];var length=0;while(length<bytes.Length){var read=await context.Request.Body.ReadAsync(bytes.AsMemory(length),context.RequestAborted);if(read==0)break;length+=read;}
            Rules.Require(length is >0 and <=5_000_000,"file_too_large","Görsel 1–5.000.000 bayt olmalıdır.",413);Array.Resize(ref bytes,length);
            var requestHash=IdentityService.Hash(Convert.ToHexString(SHA256.HashData(bytes))+":"+category+":"+procedureId+":"+type);var receiptId=IdentityService.Hash($"attachment:{patientId}:{key}");
            var attachment=store.Write(t=>
            {
                var receipt=t.Get<CommandReceipt>(owner,receiptId);if(receipt!=null&&receipt.ExpiresAt>clock.GetUtcNow()){Rules.Require(receipt.RequestHash==requestHash,"idempotency_conflict","İşlem anahtarı başka içerikle kullanıldı.",409);return t.Need<Attachment>(owner,receipt.ResourceId);}
                clinical.Parent(t,owner,patientId,true);if(procedureId.Length>0)Rules.Require(t.Need<Procedure>(owner,procedureId).PatientId==patientId,"patient_mismatch","İşlem bu hastaya ait değil.");var all=t.All<Attachment>(owner);Rules.Require(all.Count(a=>a.DeletedAt==null)<100&&all.Count(a=>a.PatientId==patientId&&a.DeletedAt==null)<20,"storage_limit","Görsel kapasitesine ulaşıldı. Önce kullanılmayan görselleri kaldırın.",409);Rules.Require(all.Count(a=>Rules.LocalDate(a.CreatedAt)==Rules.LocalDate(clock.GetUtcNow()))<50,"upload_limit","Günlük görsel yükleme sınırına ulaşıldı.",429);
                var a=new Attachment{PatientId=patientId,ProcedureId=procedureId.Length>0?procedureId:null,Category=category,ContentType=type,SizeBytes=length};t.Put(owner,a,clock.GetUtcNow());t.Put(owner,new CommandReceipt{Id=receiptId,RequestHash=requestHash,ResourceId=a.Id,ExpiresAt=clock.GetUtcNow().AddHours(24)},clock.GetUtcNow());t.Advance(owner,clock.GetUtcNow());return a;
            });
            if(attachment.Status!="processing")return attachment;
            try
            {
                var thumbnail=processor.Thumbnail(bytes,type);await storage.Write(attachment.Id,bytes,thumbnail,context.RequestAborted);
                var result=store.Write(t=>{var row=t.Need<Attachment>(owner,attachment.Id);if(row.Status=="processing"){row.Status="ready";t.Put(owner,row,clock.GetUtcNow());t.Advance(owner,clock.GetUtcNow());}return row;});
                if(result.DeletedAt!=null)storage.Delete(result.Id);return result;
            }
            catch(Exception ex)when(ex is DomainException or IOException or OperationCanceledException)
            {
                store.Write(t=>{var row=t.Need<Attachment>(owner,attachment.Id);if(row.Status=="processing"){row.Status=ex is DomainException?"rejected":"failed";row.ErrorCode=ex is DomainException d?d.Code:"local_processing_failed";t.Put(owner,row,clock.GetUtcNow());t.Advance(owner,clock.GetUtcNow());}return 0;});storage.Delete(attachment.Id);
                if(ex is DomainException)throw;throw new DomainException(503,"local_processing_failed","Yerel görsel işlenemedi. Kayıt durumu korunmuştur.");
            }
        }
        finally{capacity.Release();}
    }
    public IResult Content(HttpContext c,string id,string variant)
    {
        var a=store.Read(t=>{var row=t.Need<Attachment>(c.Owner(),id);clinical.Parent(t,c.Owner(),row.PatientId);Rules.Require(row.Status=="ready"&&row.DeletedAt==null,"image_not_ready","Görsel henüz hazır değil veya kaldırılmış.",404);return row;});
        return Results.Stream(storage.Read(a.Id,variant),variant=="thumbnail"?"image/jpeg":a.ContentType);
    }
    public Attachment Delete(HttpContext c,string id)
    {
        var a=clinical.Command(c,$"attachment.delete:{id}",new{},(t,o)=>{var row=t.Need<Attachment>(o,id);Rules.Match(row,c.Etag());row.Status="deleting";row.DeletedAt=clock.GetUtcNow();t.Put(o,row,clock.GetUtcNow());return row;});
        if(a.Status=="deleted")return a;
        try{storage.Delete(a.Id);}catch(IOException){return a;}
        return store.Write(t=>{var row=t.Need<Attachment>(c.Owner(),id);row.Status="deleted";t.Put(c.Owner(),row,clock.GetUtcNow());t.Advance(c.Owner(),clock.GetUtcNow());return row;});
    }
    public Attachment Reconcile(HttpContext c,string id)=>clinical.Command(c,$"attachment.reconcile:{id}",new{},(t,o)=>
    {
        var row=t.Need<Attachment>(o,id);Rules.Match(row,c.Etag());if(row.Status=="processing"&&row.CreatedAt<clock.GetUtcNow().AddMinutes(-2)){row.Status=storage.Complete(id)?"ready":"failed";row.ErrorCode=row.Status=="failed"?"processing_interrupted":null;t.Put(o,row,clock.GetUtcNow());}return row;
    });
}
