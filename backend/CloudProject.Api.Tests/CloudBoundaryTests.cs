using System.Text.Json;
using Amazon.S3;
using Amazon.Runtime;
using ToothFairy;
using Xunit;
public sealed class CloudBoundaryTests
{
    [Fact] public async Task Real_S3_SDK_POST_policy_binds_exact_size_key_type_checksum_and_short_expiry()
    {
        var clock=new TestClock{Now=DateTimeOffset.UtcNow};using var s3=new AmazonS3Client(new BasicAWSCredentials("localtest","localtest"),new AmazonS3Config{RegionEndpoint=Amazon.RegionEndpoint.EUNorth1});
        var intent=new UploadIntent{ObjectKey="incoming/synthetic/attachment/nonce",SizeBytes=5_000_000,ContentType="image/png",Sha256=Convert.ToBase64String(new byte[32]),Signature="synthetic",ExpiresAt=clock.Now.AddMinutes(5)};
        var form=await new S3CloudObjects(s3,ServerlessAuthenticationTests.Options(),clock).Authorize(intent);
        Assert.StartsWith("https://",form.Url);Assert.Equal(intent.ObjectKey,form.Fields["key"]);Assert.Equal("image/png",form.Fields["Content-Type"]);Assert.Equal(intent.Sha256,form.Fields["x-amz-checksum-sha256"]);
        using var policy=JsonDocument.Parse(Convert.FromBase64String(form.Fields.Single(p=>p.Key.Equals("policy",StringComparison.OrdinalIgnoreCase)).Value));var conditions=policy.RootElement.GetProperty("conditions").EnumerateArray();
        var limit=Assert.Single(conditions,c=>c.ValueKind==JsonValueKind.Array&&c[0].GetString()=="content-length-range");Assert.Equal(5_000_000,limit[1].GetInt64());Assert.Equal(5_000_000,limit[2].GetInt64());
        Assert.True(policy.RootElement.GetProperty("expiration").GetDateTimeOffset()<=clock.Now.AddMinutes(5));
    }
    [Fact] public void Production_bootstrap_requires_strong_credentials_and_an_empty_directory()
    {
        using var fixture=new ApiFixture();var store=new LocalStore(Path.Combine(fixture.DirectoryPath,"empty-cloud-test.db"));var identity=new IdentityService(store,fixture.Clock,ServerlessAuthenticationTests.Options());
        Assert.Throws<DomainException>(()=>identity.InitializeProductionAdministrator("synthetic.admin","Synthetic Admin","short","short"));
        var password=ApiFixture.Secret();identity.InitializeProductionAdministrator("synthetic.admin","Synthetic Admin",password,password);var login=identity.Login("synthetic.admin",password,"loopback-test");Assert.Equal("Administrator",login.Actor.User.Role);Assert.False(login.Actor.User.DemoCredential);
        Assert.Equal(409,Assert.Throws<DomainException>(()=>identity.InitializeProductionAdministrator("other.admin","Synthetic",password,password)).Status);
    }
}
