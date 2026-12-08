using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace ToothFairy;

public sealed record ExternalIdentity(string TenantId,string ObjectId,DateTimeOffset IssuedAt=default)
{
    public string Key=>IdentityService.Hash(TenantId+":"+ObjectId);
}
public interface IEntraTokenValidator : IExternalIdentityProvider
{
    Task<ExternalIdentity> Validate(string token,CancellationToken cancellation=default);
}
public sealed class EntraTokenValidator : IEntraTokenValidator
{
    private readonly CloudOptions options;
    private readonly IConfigurationManager<OpenIdConnectConfiguration>? configuration;
    public bool IsConfigured=>options.Enabled&&Guid.TryParse(options.EntraTenantId,out _)&&Guid.TryParse(options.EntraAudience,out _);
    public EntraTokenValidator(CloudOptions options,IConfigurationManager<OpenIdConnectConfiguration>? configuration=null)
    {
        this.options=options;
        this.configuration=configuration??(IsConfigured?new ConfigurationManager<OpenIdConnectConfiguration>(
            $"https://login.microsoftonline.com/{options.EntraTenantId}/v2.0/.well-known/openid-configuration",new OpenIdConnectConfigurationRetriever(),new HttpDocumentRetriever{RequireHttps=true}):null);
    }
    public async Task<ExternalIdentity> Validate(string token,CancellationToken cancellation=default)
    {
        Rules.Require(IsConfigured,"entra_not_configured","Microsoft girişi henüz yapılandırılmadı.",503);
        Rules.Require(token.Length is >0 and <=16_384,"invalid_bearer","Microsoft oturumu doğrulanamadı.",401);
        for(var attempt=0;attempt<2;attempt++)
        {
            try
            {
                var metadata=await configuration!.GetConfigurationAsync(cancellation);
                var principal=new JwtSecurityTokenHandler{MapInboundClaims=false}.ValidateToken(token,new TokenValidationParameters{
                    ValidateIssuer=true,ValidIssuer=$"https://login.microsoftonline.com/{options.EntraTenantId}/v2.0",
                    ValidateAudience=true,ValidAudience=options.EntraAudience,ValidateLifetime=true,RequireExpirationTime=true,
                    RequireSignedTokens=true,ValidateIssuerSigningKey=true,IssuerSigningKeys=metadata.SigningKeys,
                    ValidAlgorithms=[SecurityAlgorithms.RsaSha256],ClockSkew=TimeSpan.FromSeconds(60)
                },out _);
                var tenant=principal.FindFirst("tid")?.Value;var subject=principal.FindFirst("oid")?.Value;
                Rules.Require(tenant==options.EntraTenantId&&Guid.TryParse(subject,out _)&&principal.FindFirst("ver")?.Value=="2.0"&&
                    (principal.FindFirst("scp")?.Value.Split(' ',StringSplitOptions.RemoveEmptyEntries).Contains(options.EntraScope)??false),"invalid_bearer","Microsoft oturumu doğrulanamadı.",401);
                Rules.Require(long.TryParse(principal.FindFirst("iat")?.Value,out var issued)&&issued>0&&issued<=DateTimeOffset.UtcNow.AddSeconds(60).ToUnixTimeSeconds(),"invalid_bearer","Microsoft oturumu doğrulanamadı.",401);
                return new ExternalIdentity(tenant!,subject!,DateTimeOffset.FromUnixTimeSeconds(issued));
            }
            catch(SecurityTokenSignatureKeyNotFoundException) when(attempt==0){configuration!.RequestRefresh();}
            catch(Exception e) when(e is SecurityTokenException or ArgumentException){throw new DomainException(401,"invalid_bearer","Microsoft oturumu doğrulanamadı.");}
        }
        throw new DomainException(401,"invalid_bearer","Microsoft oturumu doğrulanamadı.");
    }
}
