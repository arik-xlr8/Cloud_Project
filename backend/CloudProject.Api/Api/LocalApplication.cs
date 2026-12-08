using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Amazon;
using Amazon.DynamoDBv2;
using Amazon.S3;
using Amazon.SecretsManager;
using Amazon.SimpleSystemsManagement;
using Amazon.AspNetCore.DataProtection.SSM;

namespace ToothFairy;
public static class LocalApplication
{
    public static string DataDirectory(IConfiguration config,IHostEnvironment environment) => Path.GetFullPath(config["Local:DataDirectory"]??Path.Combine(environment.ContentRootPath,"../../.local"));
    public static void AddLocalApplication(this WebApplicationBuilder builder)
    {
        if(!builder.Environment.IsDevelopment()&&builder.Configuration.GetValue<bool>("Local:Enabled"))throw new InvalidOperationException("Local persistence/authentication cannot be enabled in production.");
        var cloud=builder.Configuration.GetSection("Cloud").Get<CloudOptions>()??new CloudOptions();cloud.Validate();
        if(cloud.Enabled&&builder.Configuration.GetValue<bool>("Local:Enabled"))throw new InvalidOperationException("Local and cloud adapters cannot be combined.");
        builder.Services.AddSingleton(cloud);
        builder.Services.ConfigureHttpJsonOptions(o=>
        {
            o.SerializerOptions.UnmappedMemberHandling=JsonUnmappedMemberHandling.Disallow;
            o.SerializerOptions.RespectNullableAnnotations=true;
            o.SerializerOptions.TypeInfoResolverChain.Insert(0,new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver{Modifiers={type=>
            {
                if(!type.Type.Name.EndsWith("Input",StringComparison.Ordinal))return;
                var nullability=new System.Reflection.NullabilityInfoContext();
                foreach(var property in type.Properties)
                    if(property.AttributeProvider is System.Reflection.PropertyInfo info && nullability.Create(info).ReadState==System.Reflection.NullabilityState.NotNull && property.Name!="isActive")property.IsRequired=true;
            }}});
        });
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IDocumentStore>(services=>
        {
            if(!builder.Environment.IsDevelopment()||!builder.Configuration.GetValue<bool>("Local:Enabled"))throw new InvalidOperationException("No production persistence adapter configured.");
            return new LocalStore(Path.Combine(DataDirectory(builder.Configuration,builder.Environment),"tooth-fairy.db"));
        });
        builder.Services.AddSingleton<IdentityService>();
        builder.Services.AddSingleton<ClinicalService>();
        builder.Services.AddSingleton<SchedulingService>();
        builder.Services.AddSingleton<IAttachmentProcessor,LocalImageProcessor>();
        builder.Services.AddSingleton<IPrivateAttachmentStorage>(_=>new LocalAttachmentStorage(DataDirectory(builder.Configuration,builder.Environment)));
        builder.Services.AddSingleton<AttachmentService>();
        builder.Services.AddSingleton<IEntraTokenValidator,EntraTokenValidator>();
        var protection=builder.Services.AddDataProtection().SetApplicationName(cloud.Enabled?"ToothFairy.Cloud.v1":"ToothFairy.Local");
        if(cloud.Enabled)
        {
            var region=RegionEndpoint.GetBySystemName(cloud.Region);
            builder.Services.AddSingleton<IAmazonDynamoDB>(_=>new AmazonDynamoDBClient(region));
            builder.Services.AddSingleton<IAmazonS3>(_=>new AmazonS3Client(region));
            builder.Services.AddSingleton<IAmazonSecretsManager>(_=>new AmazonSecretsManagerClient(region));
            builder.Services.AddSingleton<IAmazonSimpleSystemsManagement>(_=>new AmazonSimpleSystemsManagementClient(region));
            builder.Services.AddSingleton<IDocumentStore>(s=>new DynamoDocumentStore(s.GetRequiredService<IAmazonDynamoDB>(),cloud.TableName,s.GetRequiredService<TimeProvider>()));
            builder.Services.AddSingleton<ICloudObjects,S3CloudObjects>();
            builder.Services.AddSingleton<IUploadIntentSigner,ManagedUploadSigner>();
            builder.Services.AddSingleton<CloudAttachmentService>();
            protection.PersistKeysToAWSSystemsManager(cloud.DataProtectionPrefix,o=>{o.KMSKeyId="alias/aws/ssm";o.TierStorageMode=TierStorageMode.StandardOnly;});
            builder.Services.AddCors(o=>o.AddPolicy("frontend",p=>p.WithOrigins(cloud.AllowedOrigins).AllowCredentials()
                .WithMethods("GET","POST","PUT","PATCH","DELETE","OPTIONS")
                .WithHeaders("Content-Type","X-CSRF-Token","Authorization","X-App-Session","X-Session-Transport","If-Match","Idempotency-Key")
                .WithExposedHeaders("ETag")));
        }
        else if(builder.Environment.IsDevelopment()) protection.PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(DataDirectory(builder.Configuration,builder.Environment),"keys")));
        builder.Services.AddAntiforgery(o=>{o.HeaderName="X-CSRF-Token";o.Cookie.Name="__Host-ToothFairyCsrf";o.Cookie.SecurePolicy=CookieSecurePolicy.Always;o.Cookie.HttpOnly=true;o.Cookie.SameSite=SameSiteMode.Strict;o.Cookie.Path="/";});
    }
    public static void UseLocalApplication(this WebApplication app)
    {
        var cloud=app.Services.GetRequiredService<CloudOptions>();
        if(cloud.Enabled)app.UseCors("frontend");
        app.Use(async(c,next)=>
        {
            c.Response.Headers["Referrer-Policy"]="no-referrer";
            c.Response.Headers["X-Content-Type-Options"]="nosniff";
            c.Response.Headers["X-Frame-Options"]="DENY";
            if(!c.Request.Path.StartsWithSegments("/api/v1")){await next();return;}
            c.Response.Headers.CacheControl="no-store";
            try
            {
                Rules.Require(cloud.Enabled||(app.Environment.IsDevelopment()&&app.Configuration.GetValue<bool>("Local:Enabled")),"not_configured","Uygulama henüz yapılandırılmadı.",503);
                if(!cloud.Enabled)Rules.Require(c.Connection.RemoteIpAddress==null||IPAddress.IsLoopback(c.Connection.RemoteIpAddress),"local_only","Yerel uygulama yalnızca bu bilgisayarda kullanılabilir.",403);
                Rules.Require(c.Request.IsHttps,"https_required","Güvenli HTTPS adresini kullanın.",400);
                var path=c.Request.Path.Value!;
                var bearer=cloud.Enabled&&c.Request.Headers["X-Session-Transport"]=="bearer";
                c.Items["bearerTransport"]=bearer;
                if(!cloud.Enabled)Rules.Require(!c.Request.Headers.ContainsKey("Authorization"),"invalid_bearer","Microsoft girişi yapılandırılmadı.",401);
                var origin=c.Request.Headers.Origin.ToString();
                if(cloud.Enabled&&origin.Length>0)Rules.Require(cloud.AllowedOrigins.Contains(origin),"invalid_origin","İstek kaynağı doğrulanamadı.",403);
                if(cloud.Enabled&&!bearer&&origin.Length>0)Rules.Require(cloud.CookieOrigins.Contains(origin),"cookie_origin","Bu adreste güvenli token girişi kullanın.",403);
                var anonymous=path is "/api/v1/auth/csrf" or "/api/v1/auth/login" or "/api/v1/auth/entra/session" or "/api/v1/auth/refresh";
                if(!anonymous)
                {
                    var authorization=c.Request.Headers.Authorization.ToString();
                    var access=authorization.StartsWith("Bearer ",StringComparison.Ordinal)?authorization[7..]:null;
                    var handle=bearer?(c.Request.Headers["X-App-Session"].Count>0?c.Request.Headers["X-App-Session"].ToString():access):c.Request.Cookies[IdentityService.CookieName];
                    var identity=c.RequestServices.GetRequiredService<IdentityService>();var actor=identity.Authenticate(handle,bearer);
                    if(actor.Session.AuthMethod=="entra")identity.ValidateExternalBinding(actor,await c.RequestServices.GetRequiredService<IEntraTokenValidator>().Validate(access??"",c.RequestAborted));
                    else Rules.Require(bearer?access==handle:authorization.Length==0,"invalid_bearer","Oturum doğrulanamadı.",401);
                    c.Items["actor"]=actor;
                    Rules.Require(!actor.User.MustChangePassword||path is "/api/v1/auth/me" or "/api/v1/auth/logout" or "/api/v1/auth/change-password","password_change_required","Devam etmeden önce şifrenizi değiştirin.",403);
                    if(!path.StartsWith("/api/v1/auth/",StringComparison.Ordinal))
                    Rules.Require(actor.User.Role==(path.StartsWith("/api/v1/admin/",StringComparison.Ordinal)?"Administrator":"Orthodontist"),"forbidden","Bu işlem için yetkiniz yok.",403);
                }
                if(c.Request.Method is not ("GET" or "HEAD" or "OPTIONS"))
                {
                    var own=$"https://{c.Request.Host}";
                    var allowed=app.Configuration["Local:BrowserOrigin"]??"https://localhost:4200";
                    Rules.Require(cloud.Enabled?cloud.AllowedOrigins.Contains(origin):origin==own||origin==allowed,"invalid_origin","İstek kaynağı doğrulanamadı.",403);
                    if(!bearer)
                    {
                        try {await c.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(c);}
                        catch(AntiforgeryValidationException){throw new DomainException(403,"csrf_failed","Güvenlik doğrulaması yenilenmeli. Sayfayı yenileyin.");}
                    }
                    if(!path.EndsWith("/upload",StringComparison.Ordinal))
                    {
                        Rules.Require(!(c.Request.ContentLength>64*1024),"body_too_large","İstek çok büyük.",413);
                        var bytes=new byte[64*1024+1];var length=0;
                        while(length<bytes.Length){var read=await c.Request.Body.ReadAsync(bytes.AsMemory(length),c.RequestAborted);if(read==0)break;length+=read;}
                        Rules.Require(length<=64*1024,"body_too_large","İstek çok büyük.",413);
                        if(path!="/api/v1/auth/refresh"&&new[]{"archive","restore","initialize","refresh","logout","reconcile"}.Contains(path.Split('/').Last())&&length>0)
                        {
                            using var document=JsonDocument.Parse(bytes.AsMemory(0,length));
                            Rules.Require(document.RootElement.ValueKind==JsonValueKind.Object&&!document.RootElement.EnumerateObject().Any(),"invalid_request","Bu işlem ek alan kabul etmez.");
                        }
                        c.Request.Body=new MemoryStream(bytes,0,length,false);
                    }
                }
                await next();
            }
            catch(DomainException ex){if(c.Items["actor"] is Actor deniedActor&&deniedActor.User.Role=="Administrator"&&c.Request.Path.StartsWithSegments("/api/v1/admin")&&c.Request.Method!="GET")c.RequestServices.GetRequiredService<IdentityService>().AuditDenied(deniedActor);c.Response.StatusCode=ex.Status;await c.Response.WriteAsJsonAsync(new{type="about:blank",title=ex.Message,status=ex.Status,code=ex.Code,traceId=c.TraceIdentifier});}
            catch(BadHttpRequestException){c.Response.StatusCode=400;await c.Response.WriteAsJsonAsync(new{title="Alanları kontrol edin.",status=400,code="invalid_request"});}
            catch(JsonException){c.Response.StatusCode=400;await c.Response.WriteAsJsonAsync(new{title="Alanları kontrol edin.",status=400,code="invalid_request"});}
        });
        app.MapIdentity();
        app.MapPatients();
        app.MapAppointments();
        app.MapProcedures();
        app.MapDashboard();
        app.MapAttachments();
    }
}
