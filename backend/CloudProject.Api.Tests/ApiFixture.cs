using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ToothFairy;

public sealed class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; }=new(2026,12,7,9,0,0,TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow()=>Now;
}
public sealed class ApiFixture : IDisposable
{
    public string DirectoryPath {get;}=Path.Combine(Path.GetTempPath(),"tooth-fairy-api-tests",Guid.NewGuid().ToString());
    public WebApplicationFactory<Program> Factory {get;}
    public TestClock Clock {get;}=new();
    public string DoctorPassword {get;}=Secret();
    public string AdminPassword {get;}=Secret();
    public IDocumentStore Store=>Factory.Services.GetRequiredService<IDocumentStore>();
    public IdentityService Identity=>Factory.Services.GetRequiredService<IdentityService>();
    public ApiFixture(Action<IServiceCollection>? configure=null)
    {
        Factory=new WebApplicationFactory<Program>().WithWebHostBuilder(b=>
        {
            b.UseEnvironment("Development");b.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(new Dictionary<string,string?>{{"Local:Enabled","true"},{"Local:DataDirectory",DirectoryPath},{"Local:BrowserOrigin","https://localhost"},{"AllowedHosts","localhost"}}));
            b.ConfigureServices(s=>{s.RemoveAll<TimeProvider>();s.AddSingleton<TimeProvider>(Clock);configure?.Invoke(s);});
        });
        Identity.Initialize(DoctorPassword,AdminPassword,"Demo Ortodontist","Demo Yönetici",true);
    }
    public HttpClient Client()=>Factory.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false,HandleCookies=true});
    public static string Secret()=>"Aa!7"+Convert.ToHexString(RandomNumberGenerator.GetBytes(18));
    public async Task<HttpClient> Login(bool admin=false)
    {
        var c=Client();await Csrf(c);var r=await c.PostAsJsonAsync("/api/v1/auth/login",new{username=admin?"arık":"gözler",password=admin?AdminPassword:DoctorPassword});r.EnsureSuccessStatusCode();await Csrf(c);return c;
    }
    public static async Task Csrf(HttpClient client)
    {
        var token=await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/csrf");client.DefaultRequestHeaders.Remove("X-CSRF-Token");client.DefaultRequestHeaders.Add("X-CSRF-Token",token.GetProperty("token").GetString());
        client.DefaultRequestHeaders.Remove("Origin");client.DefaultRequestHeaders.Add("Origin","https://localhost");
    }
    public void Dispose(){Factory.Dispose();Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();if(Directory.Exists(DirectoryPath))Directory.Delete(DirectoryPath,true);}
}
