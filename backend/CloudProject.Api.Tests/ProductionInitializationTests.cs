using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Runtime;
using ToothFairy;
using Xunit;

[Collection("DynamoLocal")]
public sealed class ProductionInitializationTests(DynamoFixture fixture)
{
    [Theory]
    [InlineData("arık", "ARIK")]
    [InlineData("gözler", "GÖZLER")]
    [InlineData("çağrı", "ÇAĞRI")]
    [InlineData("ışık", "IŞIK")]
    [InlineData("şükrü", "ŞÜKRÜ")]
    [InlineData("özge", "ÖZGE")]
    public async Task Turkish_administrator_is_persisted_and_authenticates(string username,string loginName)
    {
        using var client=fixture.Client();var table=await fixture.Table();var clock=new TestClock();
        var store=new DynamoDocumentStore(client,table,clock);
        var identity=new IdentityService(store,clock,new CloudOptions{Enabled=true});var password=ApiFixture.Secret();
        identity.InitializeProductionAdministrator(username,"Synthetic Administrator",password,password);
        var user=Assert.Single(store.Read(t=>t.All<User>(StoreTransaction.Identity)));
        Assert.Equal(username,user.NormalizedUsername);Assert.Equal("Administrator",user.Role);
        Assert.False(user.DemoCredential);
        var restarted=new IdentityService(new DynamoDocumentStore(client,table,clock),clock,new CloudOptions{Enabled=true});
        Assert.Equal(user.Id,restarted.Login(loginName,password,"local-test").Actor.User.Id);
        Assert.Equal(user.Id,restarted.Login(username.Normalize(System.Text.NormalizationForm.FormD),password,"local-test").Actor.User.Id);
        var error=Assert.Throws<DomainException>(()=>identity.InitializeProductionAdministrator(username,"Replacement",password,password));
        Assert.Equal("already_initialized",error.Code);
        Assert.Single(store.Read(t=>t.All<User>(StoreTransaction.Identity)));
    }

    [Fact]
    public async Task Concurrent_bootstraps_create_exactly_one_administrator_and_audit()
    {
        using var client=fixture.Client();var table=await fixture.Table();var password=ApiFixture.Secret();
        var results=await Task.WhenAll(Enumerable.Range(0,2).Select(_=>Task.Run(()=>
        {
            try { new IdentityService(new DynamoDocumentStore(client,table,TimeProvider.System),TimeProvider.System,new CloudOptions{Enabled=true})
                .InitializeProductionAdministrator("arık","Synthetic Administrator",password,password);return "created"; }
            catch(DomainException e) { return e.Code; }
        })));
        Assert.Equal(new[]{"already_initialized","created"},results.Order());
        var store=new DynamoDocumentStore(client,table,TimeProvider.System);
        Assert.Single(store.Read(t=>t.All<User>(StoreTransaction.Identity)));
        Assert.Single(store.Read(t=>t.All<SecurityAudit>(StoreTransaction.Identity)));
    }

    [Fact]
    public async Task Interrupted_bootstrap_has_no_visible_account_and_safe_retry_preserves_partial_rows()
    {
        var table=await fixture.Table();using var failing=new InterruptedBootstrapClient(fixture.Endpoint);using var client=fixture.Client();
        var clock=new TestClock();var password=ApiFixture.Secret();
        Assert.Throws<IOException>(()=>new IdentityService(new DynamoDocumentStore(failing,table,clock),clock,new CloudOptions{Enabled=true})
            .InitializeProductionAdministrator("arık","Synthetic Administrator",password,password));
        var store=new DynamoDocumentStore(client,table,clock);
        Assert.Empty(store.Read(t=>t.All<User>(StoreTransaction.Identity)));
        Assert.Empty(store.Read(t=>t.All<SecurityAudit>(StoreTransaction.Identity)));
        new IdentityService(store,clock,new CloudOptions{Enabled=true}).InitializeProductionAdministrator("arık","Synthetic Administrator",password,password);
        Assert.Single(store.Read(t=>t.All<User>(StoreTransaction.Identity)));
        Assert.Single(store.Read(t=>t.All<SecurityAudit>(StoreTransaction.Identity)));
        var rows=await client.QueryAsync(new QueryRequest{TableName=table,ConsistentRead=true,Select=Select.COUNT,
            KeyConditionExpression="pk=:p AND begins_with(sk,:s)",ExpressionAttributeValues=new(){{":p",new(){S=StoreTransaction.Identity}},{":s",new(){S="d#User#"}}}});
        Assert.Equal(2,rows.Count); // Failed staging remains stored but invisible; nothing was deleted.
    }

    private sealed class InterruptedBootstrapClient(string endpoint):AmazonDynamoDBClient(new BasicAWSCredentials("localtest","localtest"),new AmazonDynamoDBConfig{ServiceURL=endpoint,AuthenticationRegion="eu-north-1"})
    {
        private int writes;
        public override Task<TransactWriteItemsResponse> TransactWriteItemsAsync(TransactWriteItemsRequest request,CancellationToken cancellationToken=default)
        {if(++writes==2)throw new IOException("Synthetic interruption before commit marker");return base.TransactWriteItemsAsync(request,cancellationToken);}
    }

    [Theory]
    [InlineData("arık","ARIK")]
    [InlineData("gözler","GÖZLER")]
    [InlineData("çağrı","ÇAĞRI")]
    [InlineData("ışık","IŞIK")]
    [InlineData("şükrü","ŞÜKRÜ")]
    [InlineData("özge","ÖZGE")]
    public async Task Canonically_equivalent_usernames_cannot_race_into_two_dynamo_accounts(string username,string upper)
    {
        using var client=fixture.Client();var table=await fixture.Table();var clock=TimeProvider.System;
        var store=new DynamoDocumentStore(client,table,clock);var identity=new IdentityService(store,clock,new CloudOptions{Enabled=true});
        var password=ApiFixture.Secret();identity.InitializeProductionAdministrator("seed.admin","Synthetic Admin",password,password);
        var actor=identity.Login("seed.admin",password,"local-test").Actor;
        var results=await Task.WhenAll(new[]{username,upper.Normalize(System.Text.NormalizationForm.FormD)}.Select(name=>Task.Run(()=>{
            try{new IdentityService(new DynamoDocumentStore(client,table,clock),clock).Create(actor,name,"Synthetic Doctor",password,password,true);return "created";}
            catch(DomainException e){return e.Code;}
        })));
        Assert.Equal(new[]{"created","duplicate"},results.Order());
        var users=store.Read(t=>t.All<User>(StoreTransaction.Identity));Assert.Equal(2,users.Count);
        Assert.Single(users,u=>u.NormalizedUsername==username);
        var restarted=new IdentityService(new DynamoDocumentStore(client,table,clock),clock,new CloudOptions{Enabled=true});
        Assert.Equal(username,restarted.Login(upper,password,"local-test").Actor.User.NormalizedUsername);
    }
}

public sealed class ProductionInitializationValidationTests
{
    [Theory]
    [InlineData("mismatch","password_mismatch")]
    [InlineData("short","weak_password")]
    [InlineData("long","weak_password")]
    [InlineData("no_upper","weak_password")]
    [InlineData("no_lower","weak_password")]
    [InlineData("no_digit","weak_password")]
    [InlineData("no_symbol","weak_password")]
    [InlineData("username_in_password","weak_password")]
    [InlineData("invalid_username","invalid_username")]
    [InlineData("invalid_name","validation")]
    [InlineData("disabled","cloud_only")]
    public void Invalid_input_is_rejected_before_any_store_access(string scenario,string expected)
    {
        var password=ApiFixture.Secret();var username="arık";var name="Synthetic Administrator";
        password=scenario switch {
            "short"=>password[..8],"long"=>password+new string('a',129),
            "no_upper"=>password.ToLowerInvariant(),"no_lower"=>password.ToUpperInvariant(),
            "no_digit"=>new string(password.Where(c=>!char.IsDigit(c)).ToArray())+new string('a',12),
            "no_symbol"=>new string(password.Where(char.IsLetterOrDigit).ToArray()),
            "username_in_password"=>password+"ARIK",_=>password};
        if(scenario=="invalid_username")username="bad username";
        if(scenario=="invalid_name")name=" ";
        var confirmation=scenario=="mismatch"?password+"x":password;
        var identity=new IdentityService(new NeverAccessStore(),TimeProvider.System,new CloudOptions{Enabled=scenario!="disabled"});
        Assert.Equal(expected,Assert.Throws<DomainException>(()=>identity.InitializeProductionAdministrator(username,name,password,confirmation)).Code);
    }

    [Theory]
    [InlineData(" ARIK ","arık")]
    [InlineData(" GO\u0308ZLER ","gözler")]
    [InlineData("İPEK","ipek")]
    public void Turkish_case_and_canonical_unicode_are_preserved(string supplied,string expected)=>Assert.Equal(expected,Rules.Username(supplied));

    private sealed class NeverAccessStore:IDocumentStore
    {
        public T Read<T>(Func<IStoreTransaction,T> operation)=>throw new InvalidOperationException("Validation must not read the store.");
        public T Write<T>(Func<IStoreTransaction,T> operation)=>throw new InvalidOperationException("Validation must not acquire a lease or write.");
    }
}
