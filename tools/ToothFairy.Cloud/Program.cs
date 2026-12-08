using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Amazon;
using Amazon.Runtime;
using Amazon.DynamoDBv2;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.Extensions.Configuration;
using ToothFairy;
using ToothFairy.CloudOperator;

// Never called by the application or CI. Owner-only, explicit future activation.
if(Environment.GetEnvironmentVariable("TOOTH_FAIRY_CLOUD_CHANGE_APPROVED")!="true"||args.Length!=2||args[0] is not ("initialize-secret" or "initialize-admin"))
{Console.Error.WriteLine("Disabled. After separate provisioning approval: initialize-secret|initialize-admin <private non-secret configuration.json>.");return 2;}
var stage=InitializationStage.Configuration;
try
{
    var config=new ConfigurationBuilder().AddJsonFile(Path.GetFullPath(args[1]),false).Build();var options=config.GetSection("Cloud").Get<CloudOptions>()!;options.Validate();
    var account=config["ApprovedAccountId"]??throw new InvalidOperationException();
    var suffix=config["ApprovedProjectSuffix"]??throw new InvalidOperationException();
    if(!System.Text.RegularExpressions.Regex.IsMatch(suffix,"^[a-z0-9]{6,10}$")||options.TableName!=$"tf-{suffix}-records"||options.BucketName!=$"tf-images-{suffix}"||options.DataProtectionPrefix!=$"/toothfairy/{suffix}/data-protection")throw new InitializationGuardException(InitializationGuard.Project);
    stage=InitializationStage.Authentication;
    async Task<string> Cli(params string[] arguments){var start=new ProcessStartInfo("aws"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};foreach(var a in arguments)start.ArgumentList.Add(a);using var p=Process.Start(start)!;var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();await p.WaitForExitAsync();await stderr;if(p.ExitCode!=0)throw new InitializationGuardException(InitializationGuard.TemporaryCredentials);return await stdout;}
    using var caller=JsonDocument.Parse(await Cli("sts","get-caller-identity","--output","json","--no-cli-pager"));
    if(caller.RootElement.GetProperty("Account").GetString()!=account||!options.UploadSecretArn.StartsWith($"arn:aws:secretsmanager:eu-north-1:{account}:secret:tf-{suffix}-upload-intent-signing-",StringComparison.Ordinal))throw new InitializationGuardException(InitializationGuard.Account);
    // AWS browser-login credentials are exported only into this process's memory.
    using var value=JsonDocument.Parse(await Cli("configure","export-credentials","--format","process"));var fields=value.RootElement;
    var credentials=new SessionAWSCredentials(fields.GetProperty("AccessKeyId").GetString(),fields.GetProperty("SecretAccessKey").GetString(),fields.GetProperty("SessionToken").GetString());
    var region=RegionEndpoint.EUNorth1;
    if(args[0]=="initialize-secret")
    {
        stage=InitializationStage.SecretMetadata;
        using var secrets=new AmazonSecretsManagerClient(credentials,region);var metadata=await secrets.DescribeSecretAsync(new DescribeSecretRequest{SecretId=options.UploadSecretArn});
        if(metadata.VersionIdsToStages?.Count>0)throw new InitializationGuardException(InitializationGuard.SecretAlreadyInitialized);
        stage=InitializationStage.SecretWrite;
        await secrets.PutSecretValueAsync(new PutSecretValueRequest{SecretId=options.UploadSecretArn,ClientRequestToken=Guid.NewGuid().ToString(),SecretString=JsonSerializer.Serialize(new{current=Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))})});
    }
    else
    {
        stage=InitializationStage.AdministratorInput;
        if(Console.IsInputRedirected)throw new InitializationGuardException(InitializationGuard.InteractiveConsole);
        using var console=new UnicodeConsoleScope();
        Console.Write("Administrator username: ");var username=Console.ReadLine()??"";
        Rules.Username(username);
        Console.Write("Display name: ");var name=Console.ReadLine()??"";
        Rules.Text(name,1,100,"Display name");
        string Password(string prompt){Console.Write(prompt);var result=HiddenPasswordInput.Read(()=>Console.ReadKey(true));Console.WriteLine();return result;}
        var password=Password("Strong new password (hidden): ");var confirm=Password("Confirm (hidden): ");
        IdentityService.PasswordPolicy(password,confirm,username);
        stage=InitializationStage.TableMetadata;
        using var client=new AmazonDynamoDBClient(credentials,region);var table=await client.DescribeTableAsync(options.TableName);
        if(table.Table.TableArn!=$"arn:aws:dynamodb:eu-north-1:{account}:table/{options.TableName}")throw new InitializationGuardException(InitializationGuard.Table);
        stage=InitializationStage.AdministratorWrite;
        new IdentityService(new DynamoDocumentStore(client,options.TableName,TimeProvider.System),TimeProvider.System,options).InitializeProductionAdministrator(username,name,password,confirm);
    }
    Console.WriteLine("Approved initialization completed; no credential or key value was printed.");return 0;
}
catch(Exception error){Console.Error.WriteLine(InitializationErrors.Format(error,stage));return 1;}
