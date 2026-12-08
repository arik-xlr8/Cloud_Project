using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.DataProtection;

namespace ToothFairy;
public sealed class ClinicalService(IDocumentStore store,TimeProvider clock,IDataProtectionProvider protection)
{
    private readonly IDataProtector cursorProtector=protection.CreateProtector("ToothFairy.Pagination.v1");
    public DateTimeOffset Now=>clock.GetUtcNow();
    public static readonly string[] TreatmentNames=["Sabit ortodontik tedavi","Şeffaf plak tedavisi","Hareketli aparey tedavisi","Pekiştirme tedavisi","Diğer"];
    public static readonly string[] ProcedureNames=["İlk muayene","Ortodontik kontrol","Braket uygulaması","Braket değişimi","Ark teli değişimi","Elastik kontrolü","Şeffaf plak teslimi","Şeffaf plak kontrolü","Aparey uygulaması","Braket sökümü","Retainer uygulaması","Pekiştirme kontrolü","Vaka sunumu","Diğer"];
    public static readonly string[] WarningCodes=["missedAppointment","poorOralHygiene","elasticNonAdherence","alignerNonAdherence","bracketOrApplianceDamage","instructionNonAdherence","other"];
    public static JsonObject Extend(object item,object additions)
    {
        var result=JsonSerializer.SerializeToNode(item,StoreTransaction.Json)!.AsObject();
        foreach(var pair in JsonSerializer.SerializeToNode(additions,StoreTransaction.Json)!.AsObject())result[pair.Key]=pair.Value?.DeepClone();
        return result;
    }
    public JsonObject PatientView(IStoreTransaction t,string owner,Patient p,Dictionary<string,int>? counts=null,bool summary=false)
    {
        counts??=t.WarningCounts(owner);var view=Extend(p,new{activeWarningCount=counts.GetValueOrDefault(p.Id),countsRevision=t.Revision(owner)});
        if(summary){view.Remove("clinicalNotes");view.Remove("contact");view.Remove("searchName");}return view;
    }
    public T Read<T>(HttpContext c,Func<IStoreTransaction,string,T> read)=>store.Read(t=>read(t,c.Owner()));
    public TResult Command<T,TResult>(HttpContext c,string operation,object payload,Func<IStoreTransaction,string,T> action,Func<IStoreTransaction,string,T,TResult> project) where T:Document
    {
        var key=c.Request.Headers["Idempotency-Key"].ToString();Rules.Require(Guid.TryParse(key,out _),"idempotency_required","İşlem anahtarı gerekli.");
        var hash=IdentityService.Hash(JsonSerializer.Serialize(payload,StoreTransaction.Json));var receiptId=IdentityService.Hash(operation+":"+key);
        return store.Write(t=>
        {
            var owner=c.Owner();t.DeleteExpired<CommandReceipt>(owner,r=>r.ExpiresAt<=Now);var receipt=t.Get<CommandReceipt>(owner,receiptId);T doc;
            if(receipt!=null&&receipt.ExpiresAt>Now)
            {Rules.Require(receipt.RequestHash==hash,"idempotency_conflict","Bu işlem anahtarı başka bir içerikle kullanıldı.",409);doc=t.Need<T>(owner,receipt.ResourceId);}
            else
            {
                doc=action(t,owner);t.Advance(owner,Now);t.Put(owner,new CommandReceipt{Id=receiptId,RequestHash=hash,ResourceId=doc.Id,ExpiresAt=Now.AddHours(24)},Now);
            }
            c.Response.Headers.ETag='"'+doc.Etag+'"';return project(t,owner,doc);
        });
    }
    public T Command<T>(HttpContext c,string operation,object payload,Func<IStoreTransaction,string,T> action) where T:Document=>Command(c,operation,payload,action,(_,_,doc)=>doc);
    public object Page<T>(HttpContext c,IStoreTransaction t,IEnumerable<T> source,object? extra=null,string? revisionOwner=null)
    {
        var size=25;if(c.Request.Query.TryGetValue("pageSize",out var s))Rules.Require(int.TryParse(s,out size)&&size is >=1 and <=100,"invalid_page","Sayfa boyutu 1–100 olmalıdır.");
        var rows=source.ToList();var revision=t.Revision(revisionOwner??c.Owner());var fingerprint=IdentityService.Hash(c.Request.Path+"?"+string.Join('&',c.Request.Query.Where(p=>p.Key!="cursor").OrderBy(p=>p.Key).Select(p=>$"{p.Key}={p.Value}")));
        var offset=0;var raw=c.Request.Query["cursor"].ToString();
        if(raw.Length>0)
        {
            Cursor? parsed=null;try{parsed=JsonSerializer.Deserialize<Cursor>(cursorProtector.Unprotect(raw),StoreTransaction.Json);}catch(Exception e)when(e is System.Security.Cryptography.CryptographicException or JsonException or FormatException){throw new DomainException(400,"invalid_cursor","Sayfa bağlantısı geçersiz.");}
            Rules.Require(parsed!=null&&parsed.Owner==c.Owner()&&parsed.Filter==fingerprint,"invalid_cursor","Sayfa bağlantısı geçersiz.");
            Rules.Require(parsed!.Revision==revision,"list_changed","Liste değişti. İlk sayfadan yenileyin.",409);offset=parsed.Offset;
        }
        var next=offset+size<rows.Count?cursorProtector.Protect(JsonSerializer.Serialize(new Cursor(c.Owner(),fingerprint,revision,offset+size),StoreTransaction.Json)):null;
        return Extend(new{items=rows.Skip(offset).Take(size),nextCursor=next,generatedAt=Now,countsRevision=revision,totalCount=rows.Count},extra??new{});
    }
    private sealed record Cursor(string Owner,string Filter,long Revision,int Offset);
    public Patient Parent(IStoreTransaction t,string owner,string id,bool requireActive=false)
    {var patient=t.Need<Patient>(owner,id);if(requireActive)Rules.Require(patient.ArchivedAt==null,"patient_archived","Yeni kayıt için hastayı arşivden çıkarın.",409);return patient;}
    public Category Category(IStoreTransaction t,string owner,string id,string kind,string? oldId=null)
    {var category=t.Need<Category>(owner,id);Rules.Require(category.Kind==kind,"invalid_category","Geçerli bir kategori seçin.");Rules.Require(category.ArchivedAt==null||oldId==id,"category_archived","Arşivlenmiş kategori seçilemez.",409);return category;}
    public Preferences Initialize(IStoreTransaction t,string owner)
    {
        var existing=t.Get<Preferences>(owner,"preferences");if(existing!=null)return existing;
        foreach(var (kind,names) in new[]{("treatment",TreatmentNames),("procedure",ProcedureNames)})for(var i=0;i<names.Length;i++)t.Put(owner,new Category{Id=$"category:{kind}:{i}",Kind=kind,Name=names[i],IsSystem=true,IsFallback=i==names.Length-1},Now);
        var prefs=new Preferences{Id="preferences"};t.Put(owner,prefs,Now);return prefs;
    }
}
