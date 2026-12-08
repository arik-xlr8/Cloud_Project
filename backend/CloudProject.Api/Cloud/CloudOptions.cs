namespace ToothFairy;

public sealed class CloudOptions
{
    public bool Enabled {get;set;}
    public string Region {get;set;}="eu-north-1";
    public string TableName {get;set;}="";
    public string BucketName {get;set;}="";
    public string UploadSecretArn {get;set;}="";
    public string DataProtectionPrefix {get;set;}="";
    public string[] AllowedOrigins {get;set;}=[];
    public string[] CookieOrigins {get;set;}=[];
    public string EntraTenantId {get;set;}="";
    public string EntraAudience {get;set;}="";
    public string EntraScope {get;set;}="access_as_user";
    public void Validate()
    {
        if(!Enabled)return;
        if(Region!="eu-north-1"||string.IsNullOrWhiteSpace(TableName)||string.IsNullOrWhiteSpace(BucketName)||string.IsNullOrWhiteSpace(UploadSecretArn)||!DataProtectionPrefix.StartsWith("/toothfairy/",StringComparison.Ordinal))
            throw new InvalidOperationException("Incomplete cloud resource configuration.");
        if(AllowedOrigins.Length==0||AllowedOrigins.Any(x=>!Uri.TryCreate(x,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.GetLeftPart(UriPartial.Authority)!=x||x.Contains('*'))||CookieOrigins.Any(x=>!AllowedOrigins.Contains(x)))
            throw new InvalidOperationException("Cloud origins must be exact HTTPS origins; cookie origins must be an allowed subset.");
        if(!Guid.TryParse(EntraTenantId,out _)||!Guid.TryParse(EntraAudience,out _))throw new InvalidOperationException("Explicit Entra tenant and API audience are required.");
    }
}
