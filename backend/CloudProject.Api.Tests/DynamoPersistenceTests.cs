using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Runtime;
using ToothFairy;
using Xunit;

[CollectionDefinition("DynamoLocal",DisableParallelization=true)]
public sealed class DynamoCollection : ICollectionFixture<DynamoFixture>;

public sealed class DynamoFixture : IAsyncLifetime
{
    private Process? process;
    public string Endpoint {get;private set;}="";
    public string Root {get;private set;}="";
    public AmazonDynamoDBClient Client()=>new(new BasicAWSCredentials("localtest","localtest"),new AmazonDynamoDBConfig{ServiceURL=Endpoint,AuthenticationRegion="eu-north-1",MaxErrorRetry=1});
    public async Task InitializeAsync()
    {
        var root=new DirectoryInfo(AppContext.BaseDirectory);while(root!=null&&!File.Exists(Path.Combine(root.FullName,"global.json")))root=root.Parent;
        Root=root?.FullName??throw new InvalidOperationException("Project root missing");
        var tools=Path.Combine(Root,".tools","dynamodb-local");
        if(!File.Exists(Path.Combine(tools,"DynamoDBLocal.jar")))throw new InvalidOperationException("Install the checksum-verified DynamoDB Local described in tests/README.md. These tests never contact AWS.");
        var listener=new TcpListener(IPAddress.Loopback,0);listener.Start();var port=((IPEndPoint)listener.LocalEndpoint).Port;listener.Stop();
        Endpoint=$"http://127.0.0.1:{port}";
        var start=new ProcessStartInfo("java"){WorkingDirectory=Root,UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true};
        foreach(var arg in new[]{"-Djava.library.path="+Path.Combine(tools,"DynamoDBLocal_lib"),"-cp",tools+Path.PathSeparator+Path.Combine(tools,"DynamoDBLocal.jar")+Path.PathSeparator+Path.Combine(tools,"DynamoDBLocal_lib","*"),"DynamoLoopback",port.ToString()})start.ArgumentList.Add(arg);
        process=Process.Start(start)??throw new InvalidOperationException("DynamoDB Local did not start");
        process.BeginOutputReadLine();process.BeginErrorReadLine();
        using var client=Client();
        for(var i=0;i<100;i++){try{await client.ListTablesAsync();return;}catch(Exception)when(!process.HasExited){await Task.Delay(100);}}
        throw new InvalidOperationException("Loopback DynamoDB Local did not become ready");
    }
    public async Task<string> Table()
    {
        var name="test-"+Guid.NewGuid().ToString("N");using var client=Client();
        await client.CreateTableAsync(new CreateTableRequest{TableName=name,BillingMode=BillingMode.PAY_PER_REQUEST,
            AttributeDefinitions=[new("pk",ScalarAttributeType.S),new("sk",ScalarAttributeType.S)],KeySchema=[new("pk",KeyType.HASH),new("sk",KeyType.RANGE)]});return name;
    }
    public Task DisposeAsync(){if(process is {HasExited:false})process.Kill(true);process?.Dispose();return Task.CompletedTask;}
}

[Collection("DynamoLocal")]
public sealed class DynamoPersistenceTests(DynamoFixture fixture)
{
    [Fact]
    public async Task Two_execution_environments_cannot_book_overlapping_appointments()
    {
        var table=await fixture.Table();using var c1=fixture.Client();using var c2=fixture.Client();var clock=new TestClock();
        var stores=new[]{new DynamoDocumentStore(c1,table,clock),new DynamoDocumentStore(c2,table,clock)};
        var results=await Task.WhenAll(stores.Select(store=>Task.Run(()=>{
            try{return store.Write(t=>{var a=new Appointment{PatientId="synthetic",StartAt=clock.Now.AddHours(2),DurationMinutes=30};new SchedulingService(clock).ValidateSlot(t,"doctor",a,true);t.Put("doctor",a,clock.Now);return 201;});}
            catch(DomainException e){return e.Status;}
        })));
        Assert.Equal(new[]{201,409},results.Order());Assert.Single(stores[0].Read(t=>t.All<Appointment>("doctor")));
        Assert.Empty(stores[1].Read(t=>t.All<Appointment>("another-doctor")));
    }
    [Fact]
    public async Task Persistent_sessions_reset_and_deactivation_work_across_new_instances()
    {
        var table=await fixture.Table();using var client=fixture.Client();var clock=new TestClock();
        IDocumentStore Store()=>new DynamoDocumentStore(client,table,clock);
        var first=new IdentityService(Store(),clock);var password=ApiFixture.Secret();first.Initialize(password,ApiFixture.Secret(),"Synthetic Doctor","Synthetic Admin",true);
        var login=first.Login("gözler",password,"test-network");var second=new IdentityService(Store(),clock);
        Assert.Equal(login.Actor.User.Id,second.Authenticate(login.Handle).User.Id);
        Store().Write(t=>{var u=t.Need<User>(StoreTransaction.Identity,login.Actor.User.Id);u.IsActive=false;u.SecurityVersion++;t.Put(StoreTransaction.Identity,u,clock.Now);return 0;});
        Assert.Equal(401,Assert.Throws<DomainException>(()=>second.Authenticate(login.Handle)).Status);
        Store().Write(t=>{var u=t.Need<User>(StoreTransaction.Identity,login.Actor.User.Id);u.IsActive=true;t.Put(StoreTransaction.Identity,u,clock.Now);return 0;});
        Assert.Throws<DomainException>(()=>new IdentityService(Store(),clock).Authenticate(login.Handle));
        var next=second.Login("gözler",password,"test-network");var replacement=ApiFixture.Secret();second.ChangePassword(next.Actor,password,replacement,replacement);
        Assert.Throws<DomainException>(()=>new IdentityService(Store(),clock).Authenticate(next.Handle));
    }
    [Fact]
    public async Task Username_uniqueness_is_atomic_across_instances()
    {
        var table=await fixture.Table();using var client=fixture.Client();var clock=new TestClock();
        var results=await Task.WhenAll(Enumerable.Range(0,2).Select(_=>Task.Run(()=>{try{return new DynamoDocumentStore(client,table,clock).Write(t=>{t.Put(StoreTransaction.Identity,new User{Username="same",NormalizedUsername="same"},clock.Now);return 201;});}catch(DomainException e){return e.Status;}})));
        Assert.Equal(new[]{201,409},results.Order());
    }
    [Fact]
    public async Task Warning_counts_and_patient_indexes_remain_owner_scoped_and_transactional()
    {
        var table=await fixture.Table();using var client=fixture.Client();var clock=new TestClock();var store=new DynamoDocumentStore(client,table,clock);
        var id=store.Write(t=>{var warning=new PatientWarning{PatientId="patient-a"};t.Put("owner",warning,clock.Now);t.Put("owner",new PatientWarning{PatientId="patient-b"},clock.Now);return warning.Id;});
        Assert.Equal(1,store.Read(t=>t.WarningCounts("owner")["patient-a"]));
        store.Write(t=>{var warning=t.Need<PatientWarning>("owner",id);warning.Status="withdrawn";warning.WithdrawalReason="synthetic";t.Put("owner",warning,clock.Now);return 0;});
        Assert.False(store.Read(t=>t.WarningCounts("owner").ContainsKey("patient-a")));
        Assert.Equal("withdrawn",Assert.Single(store.Read(t=>t.PatientChildren<PatientWarning>("owner","patient-a"))).Status);
        Assert.Empty(store.Read(t=>t.PatientChildren<PatientWarning>("foreign","patient-a")));
    }
    [Fact]
    public async Task More_than_100_rows_commit_as_one_visible_revision()
    {
        var table=await fixture.Table();using var client=fixture.Client();var clock=new TestClock();var store=new DynamoDocumentStore(client,table,clock);
        store.Write(t=>{for(var i=0;i<220;i++)t.Put("owner",new ReminderState{Id="reminder-"+i,ReadAt=clock.Now},clock.Now);t.Advance("owner",clock.Now);return 0;});
        Assert.Equal(220,new DynamoDocumentStore(client,table,clock).Read(t=>t.All<ReminderState>("owner").Count));
        Assert.Equal(1,store.Read(t=>t.Revision("owner")));
    }
    [Fact]
    public async Task Interrupted_staging_never_becomes_visible_when_the_next_writer_commits()
    {
        var table=await fixture.Table();using var failing=new InterruptedClient(fixture.Endpoint);using var reader=fixture.Client();var clock=new TestClock();
        var store=new DynamoDocumentStore(failing,table,clock);
        Assert.Throws<IOException>(()=>store.Write(t=>{for(var i=0;i<220;i++)t.Put("owner",new ReminderState{Id="aborted-"+i},clock.Now);return 0;}));
        var next=new DynamoDocumentStore(reader,table,clock);Assert.Empty(next.Read(t=>t.All<ReminderState>("owner")));
        next.Write(t=>{t.Put("owner",new ReminderState{Id="committed"},clock.Now);return 0;});
        Assert.Equal("committed",Assert.Single(next.Read(t=>t.All<ReminderState>("owner"))).Id);
    }
    private sealed class InterruptedClient(string endpoint):AmazonDynamoDBClient(new BasicAWSCredentials("localtest","localtest"),new AmazonDynamoDBConfig{ServiceURL=endpoint,AuthenticationRegion="eu-north-1"})
    {
        private int writes;
        public override Task<TransactWriteItemsResponse> TransactWriteItemsAsync(TransactWriteItemsRequest request,CancellationToken cancellationToken=default)
        {if(Interlocked.Increment(ref writes)==2)throw new IOException("Simulated process interruption before commit");return base.TransactWriteItemsAsync(request,cancellationToken);}
    }
}
