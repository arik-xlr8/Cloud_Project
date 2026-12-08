using System.Net;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Runtime;
using ToothFairy;
using ToothFairy.CloudOperator;
using Xunit;

public sealed class OperatorInitializationTests
{
    [Theory]
    [InlineData(true,false,1200)]
    [InlineData(true,true,65001)]
    [InlineData(false,false,65001)]
    [InlineData(false,true,65001)]
    public void Console_encoding_selects_native_unicode_only_for_interactive_windows(bool windows,bool redirected,int expected)
    {
        var encoding=UnicodeConsoleScope.SelectEncoding(windows,redirected);
        Assert.Equal(expected,encoding.CodePage);Assert.Empty(encoding.GetPreamble());
    }

    [Theory]
    [InlineData("invalid_username","VALIDATION/invalid_username")]
    [InlineData("password_mismatch","VALIDATION/password_mismatch")]
    [InlineData("weak_password","VALIDATION/weak_password")]
    [InlineData("validation","VALIDATION/invalid_display_name")]
    [InlineData("already_initialized","GUARD/already_initialized")]
    [InlineData("cloud_only","CONFIG/cloud_disabled")]
    [InlineData("store_busy","STORAGE/store_busy")]
    public void Domain_errors_are_distinguishable_without_echoing_the_message(string code,string expected)
    {
        var sentinel=Guid.NewGuid().ToString();
        var text=InitializationErrors.Format(new DomainException(400,code,sentinel),InitializationStage.AdministratorInput);
        Assert.Contains(expected,text);Assert.DoesNotContain(sentinel,text);
    }

    [Theory]
    [InlineData("AccessDeniedException","access_denied")]
    [InlineData("ExpiredTokenException","expired_credentials")]
    [InlineData("ValidationException","request_validation")]
    [InlineData("ResourceNotFoundException","resource_not_found")]
    public void Cloud_errors_show_only_allowlisted_category_and_numeric_status(string code,string expected)
    {
        var sentinel=Guid.NewGuid().ToString();
        var error=new AmazonDynamoDBException(sentinel,ErrorType.Sender,code,sentinel,HttpStatusCode.BadRequest);
        var text=InitializationErrors.Format(error,InitializationStage.TableMetadata);
        Assert.Contains("CLOUD/"+expected,text);Assert.Contains("HTTP 400",text);Assert.DoesNotContain(sentinel,text);
    }

    [Fact]
    public void Transaction_payloads_and_unknown_exception_codes_are_never_rendered()
    {
        var sentinel=Guid.NewGuid().ToString();
        var tx=new TransactionCanceledException(sentinel){CancellationReasons=[new(){Code="ConditionalCheckFailed",Message=sentinel,Item=new(){{"private",new(){S=sentinel}}}},new(){Code=sentinel,Message=sentinel}]};
        var text=InitializationErrors.Format(tx,InitializationStage.AdministratorWrite);
        Assert.Contains("condition_failed,other",text);Assert.Contains("outcome may be unknown",text);Assert.DoesNotContain(sentinel,text);
        Assert.DoesNotContain(sentinel,InitializationErrors.Format(new DomainException(400,sentinel,sentinel),InitializationStage.AdministratorInput));
        Assert.DoesNotContain(sentinel,InitializationErrors.Format(new InvalidOperationException(sentinel,new Exception(sentinel)),InitializationStage.AdministratorWrite));
    }

    [Fact]
    public void Existing_secret_and_wrong_table_have_explicit_guard_errors()
    {
        Assert.Contains("GUARD/secret_already_initialized",InitializationErrors.Format(new InitializationGuardException(InitializationGuard.SecretAlreadyInitialized),InitializationStage.SecretMetadata));
        Assert.Contains("CONFIG/table_guard",InitializationErrors.Format(new InitializationGuardException(InitializationGuard.Table),InitializationStage.TableMetadata));
    }

    [Theory]
    [InlineData(128,128)]
    [InlineData(129,129)]
    [InlineData(200,129)]
    public void Hidden_input_never_silently_accepts_an_overlength_password(int count,int expectedLength)
    {
        var keys=new Queue<ConsoleKeyInfo>(Enumerable.Repeat(new ConsoleKeyInfo('a',ConsoleKey.A,false,false,false),count));
        keys.Enqueue(new ConsoleKeyInfo('\r',ConsoleKey.Enter,false,false,false));
        Assert.Equal(expectedLength,HiddenPasswordInput.Read(keys.Dequeue).Length);
    }

    [Fact]
    public void Hidden_input_backspace_correctly_removes_overflow_and_turkish_characters_survive()
    {
        var keys=new Queue<ConsoleKeyInfo>(Enumerable.Repeat(new ConsoleKeyInfo('ı',ConsoleKey.I,false,false,false),132));
        foreach(var _ in Enumerable.Range(0,5))keys.Enqueue(new ConsoleKeyInfo('\b',ConsoleKey.Backspace,false,false,false));
        keys.Enqueue(new ConsoleKeyInfo('\r',ConsoleKey.Enter,false,false,false));
        var value=HiddenPasswordInput.Read(keys.Dequeue);Assert.Equal(127,value.Length);Assert.True(value.All(c=>c=='ı'));
    }
}
