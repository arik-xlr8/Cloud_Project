using ToothFairy;
using Xunit;

public sealed class PersistenceTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "tooth-fairy-tests", Guid.NewGuid().ToString());
    private string PathName => Path.Combine(directory, "test.db");
    [Fact] public void RestartPreservesRecordsAndOwnership()
    {
        var store = new LocalStore(PathName); var p = new Patient { DisplayName = "Demo Hasta 001" };
        store.Write(t => { t.Put("owner-a", p, DateTimeOffset.UtcNow); return 0; });
        var restarted = new LocalStore(PathName);
        Assert.Equal(p.DisplayName, restarted.Read(t => t.Need<Patient>("owner-a", p.Id)).DisplayName);
        Assert.Null(restarted.Read(t => t.Get<Patient>("owner-b", p.Id)));
    }
    [Fact] public void FailedTransactionLeavesNoPartialRecords()
    {
        var store = new LocalStore(PathName);
        Assert.Throws<DomainException>(() => store.Write<int>(t => { t.Put("a", new Patient(), DateTimeOffset.UtcNow); throw new DomainException(409,"test","test"); }));
        Assert.Empty(store.Read(t => t.All<Patient>("a")));
    }
    [Fact] public async Task ConcurrentTransactionsDoNotLoseRevisions()
    {
        var store = new LocalStore(PathName);
        await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => Task.Run(() => store.Write(t => t.Advance("a", DateTimeOffset.UtcNow)))));
        Assert.Equal(12, store.Read(t => t.Revision("a")));
    }
    [Theory] [InlineData(" GÖZLER ","gözler")] [InlineData("ARIK","arık")] [InlineData("İREM","irem")]
    public void TurkishUsernameNormalization(string input, string expected) => Assert.Equal(expected, Rules.Username(input));
    [Theory] [InlineData("a b")] [InlineData("ab")] [InlineData("ab\u200bc")]
    public void InvisibleOrInvalidUsernamesRejected(string input) => Assert.Throws<DomainException>(() => Rules.Username(input));
    public void Dispose() { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); if(Directory.Exists(directory)) Directory.Delete(directory,true); }
}
