using System.Globalization;
using System.Text;
using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;

namespace ToothFairy;

/// <summary>
/// Strongly consistent owner queries; no Scan or eventually consistent GSI.
/// A fenced lease serializes a writer, including its read/validate phase.
/// Staged rows become visible together at the atomic transaction-marker/guard
/// commit, even when a clinical command exceeds DynamoDB's 100-action limit.
/// Readers validate the owner revision after reading and retry across commits.
/// An abandoned staging transaction never becomes visible under a later lease.
/// </summary>
public sealed class DynamoDocumentStore(IAmazonDynamoDB client,string table,TimeProvider clock) : IDocumentStore
{
    public T Read<T>(Func<IStoreTransaction,T> operation)=>Execute(operation,false);
    public T Write<T>(Func<IStoreTransaction,T> operation)=>Execute(operation,true);
    private T Execute<T>(Func<IStoreTransaction,T> operation,bool write)
    {
        for(var attempt=0;attempt<24;attempt++)
        {
            using var tx=new DynamoTransaction(client,table,clock,write);
            try
            {
                var result=operation(tx);
                if(write)tx.Commit();else if(!tx.Unchanged())throw new StoreConflictException();
                return result;
            }
            catch(DomainException) when(!write&&!tx.Unchanged()) { }
            catch(StoreConflictException) { }
            catch(ConditionalCheckFailedException) { }
            catch(TransactionCanceledException e) when(e.CancellationReasons?.Any(x=>x.Code is "ConditionalCheckFailed" or "TransactionConflict")==true) { }
            Thread.Sleep(Random.Shared.Next(10,40));
        }
        throw new DomainException(503,"store_busy","Kayıtlar güncelleniyor. Biraz sonra yeniden deneyin.");
    }
}

internal sealed class StoreConflictException : Exception;
internal sealed class WarningCount : Document { public int Count {get;set;} }
internal sealed record RecordReference(string Id);

internal sealed class DynamoTransaction(IAmazonDynamoDB client,string table,TimeProvider clock,bool writable) : IStoreTransaction,IDisposable
{
    private readonly string transactionId=Guid.NewGuid().ToString("N");
    private readonly Dictionary<string,long> snapshots=[];
    private readonly Dictionary<string,string?> staged=[];
    private readonly Dictionary<string,long?> commits=[];
    private string? writeOwner;
    private bool committed;
    private static AttributeValue S(string value)=>new(){S=value};
    private static AttributeValue N(long value)=>new(){N=value.ToString(CultureInfo.InvariantCulture)};
    private static Dictionary<string,AttributeValue> Key(string owner,string key)=>new(){{"pk",S(owner)},{"sk",S(key)}};
    private static string DocumentKey<T>(string id)=>$"d#{typeof(T).Name}#{id}";
    private static string? String(Dictionary<string,AttributeValue>? item,string name)=>item!=null&&item.TryGetValue(name,out var value)?value.S:null;
    private static long Number(Dictionary<string,AttributeValue>? item,string name)=>item!=null&&item.TryGetValue(name,out var value)&&long.TryParse(value.N,out var n)?n:0;
    private Dictionary<string,AttributeValue> GetItem(string owner,string key)=>client.GetItemAsync(new GetItemRequest{TableName=table,Key=Key(owner,key),ConsistentRead=true}).GetAwaiter().GetResult().Item??[];
    private long Now=>clock.GetUtcNow().ToUnixTimeMilliseconds();
    private long Snapshot(string owner)
    {
        if(snapshots.TryGetValue(owner,out var value))return value;
        if(writable)
        {
            if(writeOwner!=null&&writeOwner!=owner)throw new InvalidOperationException("A write transaction must stay in one owner partition.");
            var response=client.UpdateItemAsync(new UpdateItemRequest{
                TableName=table,Key=Key(owner,"$guard"),
                UpdateExpression="SET #lease=:id, #until=:until, #version=if_not_exists(#version,:zero)",
                ConditionExpression="attribute_not_exists(#lease) OR #until < :now",
                ExpressionAttributeNames=new(){{"#lease","lease"},{"#until","leaseUntil"},{"#version","version"}},
                ExpressionAttributeValues=new(){{":id",S(transactionId)},{":until",N(Now+15_000)},{":now",N(Now)},{":zero",N(0)}},ReturnValues=ReturnValue.ALL_NEW
            }).GetAwaiter().GetResult();
            writeOwner=owner;value=Number(response.Attributes,"version");
        }
        else value=Number(GetItem(owner,"$guard"),"version");
        snapshots.Add(owner,value);return value;
    }
    private string? Visible(string owner,Dictionary<string,AttributeValue> item)
    {
        var snapshot=Snapshot(owner);var tx=String(item,"transaction");
        if(tx==null)return String(item,"current");
        var cacheKey=owner+":"+tx;
        if(!commits.TryGetValue(cacheKey,out var version))
        {
            var marker=GetItem(owner,"$tx#"+tx);
            version=String(marker,"status")=="committed"?Number(marker,"version"):null;commits[cacheKey]=version;
        }
        return version!=null&&version<=snapshot?String(item,"next"):String(item,"current");
    }
    private string? GetBody(string owner,string key)
    {
        Snapshot(owner);if(writable&&staged.TryGetValue(key,out var value))return value;
        return Visible(owner,GetItem(owner,key));
    }
    private Dictionary<string,string> Query(string owner,string prefix)
    {
        Snapshot(owner);var values=new Dictionary<string,string>();Dictionary<string,AttributeValue>? after=null;
        do
        {
            var page=client.QueryAsync(new QueryRequest{TableName=table,ConsistentRead=true,
                KeyConditionExpression="pk=:owner AND begins_with(sk,:prefix)",
                ExpressionAttributeValues=new(){{":owner",S(owner)},{":prefix",S(prefix)}},ExclusiveStartKey=after
            }).GetAwaiter().GetResult();
            foreach(var item in page.Items??[])if(Visible(owner,item) is {} body)values[item["sk"].S]=body;
            after=page.LastEvaluatedKey;
        }while(after?.Count>0);
        if(writable)foreach(var pair in staged.Where(x=>x.Key.StartsWith(prefix,StringComparison.Ordinal)))
            if(pair.Value==null)values.Remove(pair.Key);else values[pair.Key]=pair.Value;
        return values;
    }
    public T? Get<T>(string owner,string id) where T:Document=>GetBody(owner,DocumentKey<T>(id)) is {} body?JsonSerializer.Deserialize<T>(body,StoreTransaction.Json):null;
    public T Need<T>(string owner,string id) where T:Document=>Get<T>(owner,id)??throw new DomainException(404,"not_found","Kayıt bulunamadı.");
    public List<T> All<T>(string owner) where T:Document=>Query(owner,$"d#{typeof(T).Name}#").OrderBy(x=>x.Key,StringComparer.Ordinal).Select(x=>JsonSerializer.Deserialize<T>(x.Value,StoreTransaction.Json)!).ToList();
    public User? FindUser(string normalizedUsername)
    {
        var body=GetBody(StoreTransaction.Identity,"$username#"+IdentityService.Hash(normalizedUsername));
        return body==null?null:Get<User>(StoreTransaction.Identity,JsonSerializer.Deserialize<RecordReference>(body,StoreTransaction.Json)!.Id);
    }
    public List<T> PatientChildren<T>(string owner,string patientId) where T:Document=>References<T>(owner,"$patient#"+patientId+"#"+typeof(T).Name+"#");
    private List<T> References<T>(string owner,string prefix) where T:Document=>Query(owner,prefix).Values.Select(body=>JsonSerializer.Deserialize<RecordReference>(body,StoreTransaction.Json)!.Id).Distinct().Select(id=>Get<T>(owner,id)).OfType<T>().ToList();
    public List<Appointment> Calendar(string owner,DateTimeOffset start,DateTimeOffset end)
    {
        var rows=new Dictionary<string,Appointment>();
        for(var day=DateOnly.FromDateTime(start.UtcDateTime);day<=DateOnly.FromDateTime(end.UtcDateTime);day=day.AddDays(1))
            foreach(var row in References<Appointment>(owner,"$day#"+day.ToString("yyyyMMdd",CultureInfo.InvariantCulture)+"#"))rows[row.Id]=row;
        return rows.Values.Where(a=>a.StartAt<end&&a.EndAt>start).ToList();
    }
    private static IEnumerable<string> Indexes(Document document)
    {
        var parent=document switch{PatientWarning p=>p.PatientId,Appointment a=>a.PatientId,Procedure p=>p.PatientId,Attachment a=>a.PatientId,ClinicalEvent e=>e.PatientId,_=>null};
        if(parent!=null)yield return $"$patient#{parent}#{document.GetType().Name}#{document.Id}";
        if(document is Appointment appointment)
            for(var day=DateOnly.FromDateTime(appointment.StartAt.UtcDateTime);day<=DateOnly.FromDateTime(appointment.EndAt.UtcDateTime);day=day.AddDays(1))
                yield return "$day#"+day.ToString("yyyyMMdd",CultureInfo.InvariantCulture)+"#"+document.Id;
        if(document is User user)yield return "$username#"+IdentityService.Hash(user.NormalizedUsername);
    }
    public void Put<T>(string owner,T item,DateTimeOffset now) where T:Document
    {
        if(!writable)throw new InvalidOperationException("Read transaction cannot write.");
        Snapshot(owner);var old=Get<T>(owner,item.Id);
        if(item is User user)
        {
            var existing=FindUser(user.NormalizedUsername);
            Rules.Require(existing==null||existing.Id==user.Id,"duplicate","Bu kullanıcı adı zaten kullanılıyor.",409);
        }
        if(item.CreatedAt==default)item.CreatedAt=now;item.UpdatedAt=now;item.Etag=Guid.NewGuid().ToString("N");
        var body=JsonSerializer.Serialize(item,StoreTransaction.Json);
        Rules.Require(Encoding.UTF8.GetByteCount(body)<=160_000,"record_too_large","Kayıt çok büyük.",413);
        staged[DocumentKey<T>(item.Id)]=body;
        if(old!=null)foreach(var key in Indexes(old))staged[key]=null;
        foreach(var key in Indexes(item))staged[key]=JsonSerializer.Serialize(new RecordReference(item.Id),StoreTransaction.Json);
        if(item is PatientWarning warning)
        {
            var delta=(warning.Status=="active"?1:0)-(old is PatientWarning before&&before.Status=="active"?1:0);
            if(delta!=0){var count=Get<WarningCount>(owner,warning.PatientId)??new WarningCount{Id=warning.PatientId};count.Count+=delta;Put(owner,count,now);}
        }
    }
    public long Revision(string owner)=>Get<OwnerRevision>(owner,"revision")?.Revision??0;
    public long Advance(string owner,DateTimeOffset now){var row=Get<OwnerRevision>(owner,"revision")??new OwnerRevision{Id="revision"};row.Revision++;Put(owner,row,now);return row.Revision;}
    public Dictionary<string,int> WarningCounts(string owner)=>All<WarningCount>(owner).Where(x=>x.Count>0).ToDictionary(x=>x.Id,x=>x.Count);
    public void DeleteExpired<T>(string owner,Func<T,bool> predicate) where T:Document
    {
        if(!writable)throw new InvalidOperationException();
        foreach(var doc in All<T>(owner).Where(predicate)){staged[DocumentKey<T>(doc.Id)]=null;foreach(var key in Indexes(doc))staged[key]=null;}
    }
    public bool Unchanged()=>snapshots.All(pair=>Number(GetItem(pair.Key,"$guard"),"version")==pair.Value);
    private Update GuardUpdate(bool finish)=>new(){TableName=table,Key=Key(writeOwner!,"$guard"),
        UpdateExpression=finish?"SET #version=:next REMOVE #lease, #until":"SET #until=:until",
        ConditionExpression="#lease=:id AND #until > :now AND #version=:version",
        ExpressionAttributeNames=new(){{"#lease","lease"},{"#until","leaseUntil"},{"#version","version"}},
        ExpressionAttributeValues=finish?new(){{":id",S(transactionId)},{":now",N(Now)},{":version",N(snapshots[writeOwner!])},{":next",N(snapshots[writeOwner!]+1)}}:
            new(){{":id",S(transactionId)},{":now",N(Now)},{":version",N(snapshots[writeOwner!])},{":until",N(Now+15_000)}}};
    public void Commit()
    {
        if(writeOwner==null||staged.Count==0)return;
        var batch=new List<TransactWriteItem>();var bytes=0;
        void Flush()
        {
            if(batch.Count==0)return;
            batch.Add(new TransactWriteItem{Update=GuardUpdate(false)});
            client.TransactWriteItemsAsync(new TransactWriteItemsRequest{TransactItems=batch,ClientRequestToken=Guid.NewGuid().ToString()}).GetAwaiter().GetResult();
            batch=[];bytes=0;
        }
        foreach(var (key,body) in staged)
        {
            // Read the committed predecessor, ignoring an abandoned former writer.
            var previous=Visible(writeOwner,GetItem(writeOwner,key));
            var size=Encoding.UTF8.GetByteCount(previous??"")+Encoding.UTF8.GetByteCount(body??"")+1024;
            if(batch.Count>=90||bytes+size>2_000_000)Flush();
            var item=Key(writeOwner,key);item["transaction"]=S(transactionId);
            item["current"]=previous==null?new AttributeValue{NULL=true}:S(previous);
            item["next"]=body==null?new AttributeValue{NULL=true}:S(body);
            batch.Add(new TransactWriteItem{Put=new Put{TableName=table,Item=item}});bytes+=size;
        }
        Flush();
        var marker=Key(writeOwner,"$tx#"+transactionId);marker["status"]=S("committed");marker["version"]=N(snapshots[writeOwner]+1);
        client.TransactWriteItemsAsync(new TransactWriteItemsRequest{ClientRequestToken=transactionId,
            TransactItems=[new(){Put=new Put{TableName=table,Item=marker}},new(){Update=GuardUpdate(true)}]
        }).GetAwaiter().GetResult();
        committed=true;
    }
    public void Dispose()
    {
        if(writeOwner==null||committed)return;
        try{client.UpdateItemAsync(new UpdateItemRequest{TableName=table,Key=Key(writeOwner,"$guard"),UpdateExpression="REMOVE #lease, #until",ConditionExpression="#lease=:id",
            ExpressionAttributeNames=new(){{"#lease","lease"},{"#until","leaseUntil"}},ExpressionAttributeValues=new(){{":id",S(transactionId)}}}).GetAwaiter().GetResult();}
        catch(AmazonDynamoDBException){/* Expired/fenced lease: never overwrite a newer writer. */}
    }
}
