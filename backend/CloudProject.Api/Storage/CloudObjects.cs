using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;

namespace ToothFairy;

public sealed record UploadForm(string Url,Dictionary<string,string> Fields);
public sealed record CloudObject(byte[] Bytes,string ContentType,string Signature,DateTimeOffset ModifiedAt);
public interface ICloudObjects
{
    Task<UploadForm> Authorize(UploadIntent intent,CancellationToken cancellation=default);
    Task UploadIncoming(UploadIntent intent,byte[] bytes,CancellationToken cancellation=default);
    Task<CloudObject> Read(string key,string version,CancellationToken cancellation=default);
    Task<string> Write(string key,byte[] bytes,string type,CancellationToken cancellation=default);
    Task<string> Link(string key,string version,CancellationToken cancellation=default);
    Task DeletePrefix(string prefix,CancellationToken cancellation=default);
}
public sealed class S3CloudObjects(IAmazonS3 s3,CloudOptions options,TimeProvider clock) : ICloudObjects
{
    public async Task UploadIncoming(UploadIntent intent,byte[] bytes,CancellationToken cancellation=default)
    {
        using var stream=new MemoryStream(bytes,false);
        var request=new PutObjectRequest{BucketName=options.BucketName,Key=intent.ObjectKey,InputStream=stream,ContentType=intent.ContentType,ChecksumSHA256=intent.Sha256,ServerSideEncryptionMethod=ServerSideEncryptionMethod.AES256};
        request.Metadata["intent"]=intent.Signature;await s3.PutObjectAsync(request,cancellation);
    }
    public async Task<UploadForm> Authorize(UploadIntent intent,CancellationToken cancellation=default)
    {
        var fields=new Dictionary<string,string>{{"Content-Type",intent.ContentType},{"x-amz-meta-intent",intent.Signature},{"x-amz-checksum-algorithm","SHA256"},{"x-amz-checksum-sha256",intent.Sha256},{"x-amz-server-side-encryption","AES256"}};
        var conditions=fields.Select(pair=>(S3PostCondition)S3PostCondition.ExactMatch(pair.Key,pair.Value)).ToList();
        conditions.Add(S3PostCondition.ContentLengthRange(intent.SizeBytes,intent.SizeBytes));
        var response=await s3.CreatePresignedPostAsync(new CreatePresignedPostRequest{BucketName=options.BucketName,Key=intent.ObjectKey,Expires=intent.ExpiresAt.UtcDateTime,Fields=fields,Conditions=conditions});
        return new UploadForm(response.Url,response.Fields);
    }
    public async Task<CloudObject> Read(string key,string version,CancellationToken cancellation=default)
    {
        using var response=await s3.GetObjectAsync(new GetObjectRequest{BucketName=options.BucketName,Key=key,VersionId=version},cancellation);
        Rules.Require(response.Headers.ContentLength is >0 and <=5_000_000,"file_too_large","Görsel en fazla 5 MB olabilir.",413);
        var bytes=new byte[5_000_001];var length=0;
        while(length<bytes.Length){var read=await response.ResponseStream.ReadAsync(bytes.AsMemory(length),cancellation);if(read==0)break;length+=read;}
        Rules.Require(length is >0 and <=5_000_000,"file_too_large","Görsel en fazla 5 MB olabilir.",413);Array.Resize(ref bytes,length);
        return new CloudObject(bytes,response.Headers.ContentType,response.Metadata["x-amz-meta-intent"]??"",new DateTimeOffset(response.LastModified??throw new InvalidOperationException("S3 timestamp missing")));
    }
    public async Task<string> Write(string key,byte[] bytes,string type,CancellationToken cancellation=default)
    {
        using var stream=new MemoryStream(bytes,false);
        var response=await s3.PutObjectAsync(new PutObjectRequest{BucketName=options.BucketName,Key=key,InputStream=stream,ContentType=type,ServerSideEncryptionMethod=ServerSideEncryptionMethod.AES256},cancellation);
        return response.VersionId??throw new InvalidOperationException("Application bucket versioning must be enabled.");
    }
    public Task<string> Link(string key,string version,CancellationToken cancellation=default)=>s3.GetPreSignedURLAsync(new GetPreSignedUrlRequest{
        BucketName=options.BucketName,Key=key,VersionId=version,Verb=HttpVerb.GET,Protocol=Protocol.HTTPS,Expires=clock.GetUtcNow().AddSeconds(60).UtcDateTime,
        ResponseHeaderOverrides=new ResponseHeaderOverrides{CacheControl="private, no-store"}
    });
    public async Task DeletePrefix(string prefix,CancellationToken cancellation=default)
    {
        Rules.Require(prefix.EndsWith('/')&&prefix.Split('/').Length==4,"invalid_object_prefix","Geçersiz dosya yolu.");
        string? keyMarker=null,versionMarker=null;
        do
        {
            var page=await s3.ListVersionsAsync(new ListVersionsRequest{BucketName=options.BucketName,Prefix=prefix,KeyMarker=keyMarker,VersionIdMarker=versionMarker},cancellation);
            if(page.Versions?.Count>0)
            {
                var deleted=await s3.DeleteObjectsAsync(new DeleteObjectsRequest{BucketName=options.BucketName,Objects=page.Versions.Select(v=>new KeyVersion{Key=v.Key,VersionId=v.VersionId}).ToList()},cancellation);
                if(deleted.DeleteErrors?.Count>0)throw new IOException("Private object cleanup incomplete.");
            }
            keyMarker=page.IsTruncated==true?page.NextKeyMarker:null;versionMarker=page.NextVersionIdMarker;
        }while(keyMarker!=null);
    }
}
public interface IUploadIntentSigner
{
    Task<string> Sign(UploadIntent intent,CancellationToken cancellation=default);
    Task<bool> Verify(UploadIntent intent,string signature,CancellationToken cancellation=default);
}
public sealed class ManagedUploadSigner(IAmazonSecretsManager secrets,CloudOptions options,TimeProvider clock) : IUploadIntentSigner
{
    private readonly SemaphoreSlim gate=new(1,1);
    private byte[][] keys=[];private DateTimeOffset loaded;
    private async Task<byte[][]> Keys(CancellationToken cancellation)
    {
        await gate.WaitAsync(cancellation);
        try
        {
            if(keys.Length>0&&loaded>clock.GetUtcNow().AddMinutes(-1))return keys;
            var response=await secrets.GetSecretValueAsync(new GetSecretValueRequest{SecretId=options.UploadSecretArn},cancellation);
            using var value=JsonDocument.Parse(response.SecretString??throw new InvalidOperationException("Upload signing secret is not initialized."));
            var values=new List<byte[]>{Convert.FromBase64String(value.RootElement.GetProperty("current").GetString()!)};
            if(value.RootElement.TryGetProperty("previous",out var previous)&&previous.ValueKind==JsonValueKind.String)values.Add(Convert.FromBase64String(previous.GetString()!));
            if(values.Any(k=>k.Length!=32))throw new InvalidOperationException("Invalid signing key length.");
            keys=values.ToArray();loaded=clock.GetUtcNow();return keys;
        }
        finally{gate.Release();}
    }
    public static string Canonical(UploadIntent i)=>string.Join('\n',i.OwnerId,i.Id,i.ObjectKey,i.ContentType,i.SizeBytes.ToString(System.Globalization.CultureInfo.InvariantCulture),i.Sha256,i.ExpiresAt.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture));
    private static byte[] Mac(byte[] key,UploadIntent intent)=>HMACSHA256.HashData(key,Encoding.UTF8.GetBytes(Canonical(intent)));
    public async Task<string> Sign(UploadIntent intent,CancellationToken cancellation=default)=>Convert.ToBase64String(Mac((await Keys(cancellation))[0],intent));
    public async Task<bool> Verify(UploadIntent intent,string signature,CancellationToken cancellation=default)
    {
        byte[] provided;try{provided=Convert.FromBase64String(signature);}catch(FormatException){return false;}
        return (await Keys(cancellation)).Any(key=>CryptographicOperations.FixedTimeEquals(Mac(key,intent),provided));
    }
}
