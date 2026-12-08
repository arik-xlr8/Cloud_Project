using System.Security.Cryptography;
using System.Text.Json;
using Amazon.Runtime;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using ToothFairy;
using Xunit;

public sealed class FakeSigningSecret : AmazonSecretsManagerClient
{
    public string Current {get;set;}=Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    public string? Previous {get;set;}
    public FakeSigningSecret():base(new BasicAWSCredentials("localtest","localtest"),new AmazonSecretsManagerConfig{ServiceURL="http://127.0.0.1:1",AuthenticationRegion="eu-north-1"}){}
    public override Task<GetSecretValueResponse> GetSecretValueAsync(GetSecretValueRequest request,CancellationToken cancellationToken=default)=>Task.FromResult(new GetSecretValueResponse{SecretString=JsonSerializer.Serialize(new{current=Current,previous=Previous})});
}
public sealed class FakeCloudObjects(TestClock clock) : ICloudObjects
{
    public Dictionary<(string Key,string Version),CloudObject> Data {get;}=[];
    public int Writes {get;private set;}
    public Func<Task>? BeforeWrite {get;set;}
    public Task<UploadForm> Authorize(UploadIntent intent,CancellationToken cancellation=default)=>Task.FromResult(new UploadForm("https://local-images.s3.eu-north-1.amazonaws.com",new(){["key"]=intent.ObjectKey}));
    public Task UploadIncoming(UploadIntent intent,byte[] bytes,CancellationToken cancellation=default){Data[(intent.ObjectKey,"source-1")]=new CloudObject(bytes,intent.ContentType,intent.Signature,clock.Now);return Task.CompletedTask;}
    public Task<CloudObject> Read(string key,string version,CancellationToken cancellation=default)=>Task.FromResult(Data[(key,version)]);
    public async Task<string> Write(string key,byte[] bytes,string type,CancellationToken cancellation=default){if(BeforeWrite!=null)await BeforeWrite();Writes++;var version=Guid.NewGuid().ToString();Data[(key,version)]=new CloudObject(bytes,type,"",clock.Now);return version;}
    public Task<string> Link(string key,string version,CancellationToken cancellation=default){Assert.True(Data.ContainsKey((key,version)));return Task.FromResult("https://private.example/object?short-lived-test");}
    public Task DeletePrefix(string prefix,CancellationToken cancellation=default){foreach(var key in Data.Keys.Where(k=>k.Key.StartsWith(prefix,StringComparison.Ordinal)).ToArray())Data.Remove(key);return Task.CompletedTask;}
}
public sealed class CloudAttachmentTests
{
    private sealed class Harness : IDisposable
    {
        public ApiFixture Fixture {get;}=new();public FakeSigningSecret Secret {get;}=new();public FakeCloudObjects Objects {get;}public ManagedUploadSigner Signer {get;}
        public CloudAttachmentService Service {get;}public CloudImageProcessor Processor {get;}public Actor Actor {get;}public string Patient {get;}
        public Harness(){Objects=new(Fixture.Clock);var options=ServerlessAuthenticationTests.Options();Signer=new(Secret,options,Fixture.Clock);Actor=Fixture.Identity.Login("gözler",Fixture.DoctorPassword,"local-test").Actor;
            Patient=Fixture.Store.Write(t=>{var p=new Patient();t.Put(Actor.User.Id,p,Fixture.Clock.Now);return p.Id;});
            Service=new(Fixture.Store,Fixture.Factory.Services.GetRequiredService<ClinicalService>(),Objects,Signer,Fixture.Clock);Processor=new(Fixture.Store,Objects,Signer,new LocalImageProcessor(),Fixture.Clock,options);}
        public DefaultHttpContext Context(string? etag=null,string? key=null){var c=new DefaultHttpContext();c.Items["actor"]=Actor;c.Request.Headers["Idempotency-Key"]=key??Guid.NewGuid().ToString();if(etag!=null)c.Request.Headers.IfMatch=etag;return c;}
        public CloudUploadInput Input(byte[] bytes)=>new("before",null,"image/png",bytes.Length,Convert.ToBase64String(SHA256.HashData(bytes)));
        public async Task<UploadIntent> Upload(byte[]? bytes=null){bytes??=AttachmentTests.SyntheticImage();var auth=await Service.Authorize(Context(),Patient,Input(bytes));var intent=Fixture.Store.Read(t=>t.Need<UploadIntent>(Actor.User.Id,auth.Attachment.Id));await Objects.UploadIncoming(intent,bytes);return intent;}
        public Attachment Row(string id)=>Fixture.Store.Read(t=>t.Need<Attachment>(Actor.User.Id,id));
        public Task Process(UploadIntent intent,string version="source-1")=>Processor.Process("local-images",intent.ObjectKey,version);
        public void Dispose(){Secret.Dispose();Fixture.Dispose();}
    }
    [Fact] public async Task Private_processing_validates_content_emits_thumbnail_and_duplicate_events_are_idempotent()
    {
        using var h=new Harness();var intent=await h.Upload();await h.Process(intent);Assert.Equal("ready",h.Row(intent.Id).Status);Assert.Equal(2,h.Objects.Writes);
        var thumbnail=Assert.Single(h.Objects.Data,p=>p.Key.Key.StartsWith("thumbnails/")).Value;using var bitmap=SkiaSharp.SKBitmap.Decode(thumbnail.Bytes);Assert.Equal(512,bitmap.Width);
        await h.Process(intent);await h.Process(intent,"duplicate-new-version");Assert.Equal(2,h.Objects.Writes);Assert.DoesNotContain(h.Objects.Data.Keys,k=>k.Key.StartsWith("incoming/"));
        Assert.StartsWith("https://",await h.Service.Link(h.Context(),intent.Id,"original"));
        var foreign=h.Context();foreign.Items["actor"]=new Actor(new User(),new AppSession());Assert.Equal(404,(await Assert.ThrowsAsync<DomainException>(()=>h.Service.Link(foreign,intent.Id,"original"))).Status);
    }
    [Theory][InlineData("signature")][InlineData("checksum")][InlineData("expiry")][InlineData("corrupt")][InlineData("size")]
    public async Task Invalid_uploads_are_rejected_without_publishing_private_output(string failure)
    {
        using var h=new Harness();var intent=await h.Upload(failure=="corrupt"?[1,2,3,4]:null);var source=h.Objects.Data[(intent.ObjectKey,"source-1")];
        h.Objects.Data[(intent.ObjectKey,"source-1")]=failure switch{"signature"=>source with{Signature="invalid"},"checksum"=>source with{Bytes=new byte[source.Bytes.Length]},"expiry"=>source with{ModifiedAt=intent.ExpiresAt.AddSeconds(1)},"size"=>source with{Bytes=new byte[5_000_001]},_=>source};
        await h.Process(intent);Assert.Equal("rejected",h.Row(intent.Id).Status);Assert.Empty(h.Objects.Data);Assert.Equal(0,h.Objects.Writes);
    }
    [Fact] public async Task Delete_during_processing_and_late_post_never_resurrect_objects()
    {
        using var h=new Harness();var intent=await h.Upload();var started=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var resume=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        h.Objects.BeforeWrite=async()=>{started.TrySetResult();await resume.Task;};var processing=h.Process(intent);await started.Task;
        await h.Service.Delete(h.Context(h.Row(intent.Id).Etag),intent.Id);resume.SetResult();await processing;Assert.Equal("deleted",h.Row(intent.Id).Status);Assert.Empty(h.Objects.Data);
        await h.Objects.UploadIncoming(intent,AttachmentTests.SyntheticImage());await h.Process(intent);Assert.Empty(h.Objects.Data);
    }
    [Fact] public async Task Same_command_replay_and_size_limit_do_not_create_duplicate_intents()
    {
        using var h=new Harness();var bytes=AttachmentTests.SyntheticImage();var key=Guid.NewGuid().ToString();var first=await h.Service.Authorize(h.Context(key:key),h.Patient,h.Input(bytes));var second=await h.Service.Authorize(h.Context(key:key),h.Patient,h.Input(bytes));Assert.Equal(first.Attachment.Id,second.Attachment.Id);
        Assert.Single(h.Fixture.Store.Read(t=>t.All<Attachment>(h.Actor.User.Id)));Assert.Equal(413,(await Assert.ThrowsAsync<DomainException>(()=>h.Service.Authorize(h.Context(),h.Patient,h.Input(bytes) with{SizeBytes=5_000_001}))).Status);
    }
    [Fact] public async Task Secrets_Manager_rotation_keeps_pending_intents_valid_then_retires_old_key()
    {
        using var h=new Harness();var intent=await h.Upload();var original=intent.Signature;h.Secret.Previous=h.Secret.Current;h.Secret.Current=Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));h.Fixture.Clock.Now=h.Fixture.Clock.Now.AddMinutes(2);Assert.True(await h.Signer.Verify(intent,original));
        h.Secret.Previous=null;h.Fixture.Clock.Now=h.Fixture.Clock.Now.AddMinutes(2);Assert.False(await h.Signer.Verify(intent,original));
    }
    [Fact] public async Task Real_Lambda_entry_point_decodes_versioned_S3_event_and_ignores_setup_event()
    {
        using var h=new Harness();var intent=await h.Upload();var handler=new ToothFairy.ImageProcessor.Function(h.Processor);
        await handler.Handle(JsonSerializer.SerializeToElement(new{Event="s3:TestEvent"}),new LocalLambdaContext());
        Assert.Equal(0,h.Objects.Writes);
        var notification=JsonSerializer.SerializeToElement(new{Records=new[]{new{eventSource="aws:s3",awsRegion="eu-north-1",eventName="ObjectCreated:Post",s3=new{bucket=new{name="local-images"},@object=new{key=Uri.EscapeDataString(intent.ObjectKey),versionId="source-1"}}}}});
        await handler.Handle(notification,new LocalLambdaContext());await handler.Handle(notification,new LocalLambdaContext());
        Assert.Equal("ready",h.Row(intent.Id).Status);Assert.Equal(2,h.Objects.Writes);
    }
}
