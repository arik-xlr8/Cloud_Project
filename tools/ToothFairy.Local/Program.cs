using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using ToothFairy;

Console.InputEncoding=new UTF8Encoding(false);
Console.OutputEncoding=new UTF8Encoding(false);
// Local operator tool, never referenced by or included in the API publish artifact.
if(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")!="Development")throw new InvalidOperationException("Development ortamı gerekli.");
var root=Path.GetFullPath(Environment.GetEnvironmentVariable("TOOTH_FAIRY_ROOT")??Directory.GetCurrentDirectory());
var directory=Path.Combine(root,".local");Directory.CreateDirectory(directory);
switch(args.FirstOrDefault())
{
    case "set-display-name":
        if(!Console.IsInputRedirected)throw new InvalidOperationException("JSON girişi gerekli.");
        using(var profile=JsonDocument.Parse(Console.In.ReadToEnd()))
        {
            var canonical=Rules.Username(profile.RootElement.GetProperty("username").GetString()!);
            var displayName=Rules.Text(profile.RootElement.GetProperty("displayName").GetString()!,1,100,"Görünen ad");
            var profileStore=new LocalStore(Path.Combine(directory,"tooth-fairy.db"));
            profileStore.Write(t=>
            {
                var account=t.All<User>(StoreTransaction.Identity).SingleOrDefault(u=>u.NormalizedUsername==canonical)??throw new InvalidOperationException("Hesap bulunamadı.");
                if(account.DisplayName==displayName)return 0;
                var now=DateTimeOffset.UtcNow;account.DisplayName=displayName;t.Put(StoreTransaction.Identity,account,now);t.Advance(StoreTransaction.Identity,now);
                t.Put(StoreTransaction.Identity,new SecurityAudit{TargetId=account.Id,Action="local_display_name_changed",Outcome="success"},now);return 0;
            });
        }
        Console.WriteLine("Görünen ad güncellendi; kullanıcı adı ve giriş bilgileri korundu.");break;
    case "seed-demo":
        var username=args.Length>1?args[1]:Prompt("Demo verisi eklenecek kullanıcı adı: ");
        Console.WriteLine(DemoData.Seed(directory,username)?"Sentetik demo kayıtları oluşturuldu.":"Demo zaten mevcut; kayıtlar değiştirilmedi.");break;
    case "reset-demo":
        var target=Prompt("Demo verisi sıfırlanacak kullanıcı adı: ");
        if(Prompt("Yalnızca bu demo kayıtlarını kaldırmak için RESET DEMO yazın: ")!="RESET DEMO")throw new InvalidOperationException("Sıfırlama iptal edildi.");
        DemoData.Reset(directory,target);Console.WriteLine("Demo kayıtları kaldırıldı. Hesaplar ve parolalar korunmuştur.");break;
    case "synthetic-image":
        File.WriteAllBytes(Path.Combine(directory,"synthetic.png"),DemoData.Image());Console.WriteLine("Sentetik test görseli oluşturuldu.");break;
    case "certificate":
        var tls=Path.Combine(directory,"tls");Directory.CreateDirectory(tls);
        if(File.Exists(Path.Combine(tls,"localhost.pfx"))){Console.WriteLine("Yerel sertifika mevcut.");break;}
        using(var key=RSA.Create(3072))
        {
            var request=new CertificateRequest("CN=Tooth Fairy Local",key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
            var san=new SubjectAlternativeNameBuilder();san.AddDnsName("localhost");san.AddIpAddress(System.Net.IPAddress.Loopback);san.AddIpAddress(System.Net.IPAddress.IPv6Loopback);
            request.CertificateExtensions.Add(san.Build());request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature|X509KeyUsageFlags.KeyEncipherment,true));
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection{new("1.3.6.1.5.5.7.3.1")},true));
            using var cert=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5),DateTimeOffset.UtcNow.AddMonths(3));
            File.WriteAllBytes(Path.Combine(tls,"localhost.pfx"),cert.Export(X509ContentType.Pfx));
            File.WriteAllText(Path.Combine(tls,"localhost.crt"),cert.ExportCertificatePem());
            File.WriteAllText(Path.Combine(tls,"localhost.key"),key.ExportPkcs8PrivateKeyPem());
        }
        Console.WriteLine("Yerel sertifika oluşturuldu; sistem sertifika deposu değiştirilmedi.");break;
    case "initialize":
        var store=new LocalStore(Path.Combine(directory,"tooth-fairy.db"));
        if(store.Read(t=>t.All<User>(StoreTransaction.Identity).Count)>0){Console.WriteLine("Hesaplar mevcut; hiçbir parola değiştirilmedi.");break;}
        string p1,p2,n1,n2;
        if(args.Contains("--stdin"))
        {
            if(!Console.IsInputRedirected)throw new InvalidOperationException("Gizli sağlayıcı için yönlendirilmiş giriş gerekli.");
            using var data=JsonDocument.Parse(Console.In.ReadToEnd());
            p1=data.RootElement.GetProperty("orthodontistPassword").GetString()!;p2=data.RootElement.GetProperty("administratorPassword").GetString()!;
            n1=data.RootElement.GetProperty("orthodontistName").GetString()!;n2=data.RootElement.GetProperty("administratorName").GetString()!;
        }
        else
        {
            Console.Write("gözler için görünen ad: ");n1=Console.ReadLine()??"";p1=ConfirmedPassword("gözler");
            Console.Write("arık için görünen ad: ");n2=Console.ReadLine()??"";p2=ConfirmedPassword("arık");
        }
        var changed=new IdentityService(store,TimeProvider.System).Initialize(p1,p2,n1,n2,true);
        Console.WriteLine(changed?"İki yerel hesap oluşturuldu. Yalnızca parola hash'leri saklandı.":"Hesaplar mevcut; değişiklik yapılmadı.");break;
    default: Console.WriteLine("Komutlar: certificate | initialize | set-display-name | seed-demo | reset-demo | synthetic-image. Yerel geliştirme aracıdır.");Environment.ExitCode=1;break;
}
static string Prompt(string prompt){Console.Write(prompt);return Console.ReadLine()??"";}
static string ConfirmedPassword(string label)
{
    var p=ReadSecret($"{label} geçici yerel parola: ");var again=ReadSecret("Parola tekrar: ");
    if(p!=again)throw new InvalidOperationException("Parolalar eşleşmiyor.");return p;
}
static string ReadSecret(string prompt)
{
    if(Console.IsInputRedirected)throw new InvalidOperationException("Maskeli giriş için etkileşimli terminal kullanın.");
    Console.Write(prompt);var input=new StringBuilder();
    while(true){var key=Console.ReadKey(true);if(key.Key==ConsoleKey.Enter)break;if(key.Key==ConsoleKey.Backspace){if(input.Length>0){input.Length--;Console.Write("\b \b");}}else if(!char.IsControl(key.KeyChar)&&input.Length<128){input.Append(key.KeyChar);Console.Write('*');}}
    Console.WriteLine();return input.ToString();
}
