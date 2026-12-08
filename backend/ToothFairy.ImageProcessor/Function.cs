using System.Net;
using System.Text.Json;
using Amazon;
using Amazon.DynamoDBv2;
using Amazon.S3;
using Amazon.SecretsManager;
using Amazon.Lambda.Core;
using Amazon.Lambda.Serialization.SystemTextJson;
using Microsoft.Extensions.Configuration;
using ToothFairy;

[assembly:LambdaSerializer(typeof(DefaultLambdaJsonSerializer))]
namespace ToothFairy.ImageProcessor;

public sealed class Function
{
    private readonly CloudImageProcessor processor;
    public Function()
    {
        var options=new ConfigurationBuilder().AddEnvironmentVariables().Build().GetSection("Cloud").Get<CloudOptions>()??throw new InvalidOperationException("Cloud configuration missing.");
        if(!options.Enabled||options.Region!="eu-north-1"||string.IsNullOrEmpty(options.TableName)||string.IsNullOrEmpty(options.BucketName)||string.IsNullOrEmpty(options.UploadSecretArn))throw new InvalidOperationException("Image processor configuration missing.");
        var region=RegionEndpoint.GetBySystemName(options.Region);var clock=TimeProvider.System;
        processor=new CloudImageProcessor(new DynamoDocumentStore(new AmazonDynamoDBClient(region),options.TableName,clock),
            new S3CloudObjects(new AmazonS3Client(region),options,clock),new ManagedUploadSigner(new AmazonSecretsManagerClient(region),options,clock),new LocalImageProcessor(),clock,options);
    }
    public Function(CloudImageProcessor processor)=>this.processor=processor;
    public async Task Handle(JsonElement notification,ILambdaContext context)
    {
        // S3's setup TestEvent has no Records. Never log the event (keys contain IDs).
        if(!notification.TryGetProperty("Records",out var records))return;
        using var deadline=new CancellationTokenSource(context.RemainingTime>TimeSpan.FromSeconds(5)?context.RemainingTime-TimeSpan.FromSeconds(2):TimeSpan.FromSeconds(1));
        try
        {
            foreach(var record in records.EnumerateArray())
            {
                if(record.GetProperty("eventSource").GetString()!="aws:s3"||record.GetProperty("awsRegion").GetString()!="eu-north-1"||!record.GetProperty("eventName").GetString()!.StartsWith("ObjectCreated:",StringComparison.Ordinal))continue;
                var s3=record.GetProperty("s3");var obj=s3.GetProperty("object");
                await processor.Process(s3.GetProperty("bucket").GetProperty("name").GetString()!,WebUtility.UrlDecode(obj.GetProperty("key").GetString()!),obj.TryGetProperty("versionId",out var version)?version.GetString()??"":"",deadline.Token);
            }
        }
        catch(Exception error)
        {
            // Lambda serializes unhandled exceptions: omit SDK messages, object keys and inner exceptions.
            context.Logger.LogWarning("Image event batch failed: {0}",error.GetType().Name);
            throw new InvalidOperationException("Image event processing failed; retry is safe.");
        }
        context.Logger.LogInformation("Image event batch completed.");
    }
}
