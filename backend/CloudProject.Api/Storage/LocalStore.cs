using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace ToothFairy;

// Both adapters expose an owner-scoped transaction. SQLite remains local only.
public interface IDocumentStore
{
    T Read<T>(Func<IStoreTransaction, T> operation);
    T Write<T>(Func<IStoreTransaction, T> operation);
}
public interface IStoreTransaction
{
    T? Get<T>(string owner,string id) where T:Document;
    T Need<T>(string owner,string id) where T:Document;
    List<T> All<T>(string owner) where T:Document;
    User? FindUser(string normalizedUsername);
    List<T> PatientChildren<T>(string owner,string patientId) where T:Document;
    List<Appointment> Calendar(string owner,DateTimeOffset start,DateTimeOffset end);
    void Put<T>(string owner,T item,DateTimeOffset now) where T:Document;
    long Revision(string owner);
    long Advance(string owner,DateTimeOffset now);
    Dictionary<string,int> WarningCounts(string owner);
    void DeleteExpired<T>(string owner,Func<T,bool> predicate) where T:Document;
}
public sealed class LocalStore : IDocumentStore
{
    private readonly string connectionString;
    public LocalStore(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = path, DefaultTimeout = 15, Pooling = true }.ToString();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode=WAL;
            PRAGMA synchronous=FULL;
            CREATE TABLE IF NOT EXISTS documents (
              owner TEXT NOT NULL, kind TEXT NOT NULL, id TEXT NOT NULL,
              body TEXT NOT NULL CHECK(json_valid(body)), normalized TEXT,
              parent TEXT, status TEXT, category TEXT, start_at TEXT, end_at TEXT,
              PRIMARY KEY(owner, kind, id));
            CREATE UNIQUE INDEX IF NOT EXISTS user_names ON documents(normalized) WHERE kind='User';
            CREATE INDEX IF NOT EXISTS patient_children ON documents(owner,kind,parent,status);
            CREATE INDEX IF NOT EXISTS calendar_intervals ON documents(owner,kind,status,start_at,end_at);
            CREATE INDEX IF NOT EXISTS category_status ON documents(owner,kind,category,status);
            PRAGMA user_version=1;
            """;
        command.ExecuteNonQuery();
    }
    private SqliteConnection Open() { var c = new SqliteConnection(connectionString); c.Open(); return c; }
    public T Read<T>(Func<IStoreTransaction, T> operation) => Execute(operation, false);
    public T Write<T>(Func<IStoreTransaction, T> operation) => Execute(operation, true);
    private T Execute<T>(Func<IStoreTransaction, T> operation, bool write)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction(deferred: !write);
        var result = operation(new StoreTransaction(connection, transaction, write));
        transaction.Commit();
        return result;
    }
}
public sealed class StoreTransaction(SqliteConnection connection, SqliteTransaction transaction, bool writable) : IStoreTransaction
{
    public const string Identity = "directory";
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private SqliteCommand Command(string sql, params (string Name, object? Value)[] values)
    {
        var command = connection.CreateCommand(); command.Transaction = transaction; command.CommandText = sql;
        foreach (var (name, value) in values) command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }
    public T? Get<T>(string owner, string id) where T : Document
    {
        using var cmd = Command("SELECT body FROM documents WHERE owner=$owner AND kind=$kind AND id=$id", ("$owner", owner), ("$kind", typeof(T).Name), ("$id", id));
        return cmd.ExecuteScalar() is string json ? JsonSerializer.Deserialize<T>(json, Json) : null;
    }
    public T Need<T>(string owner, string id) where T : Document => Get<T>(owner, id) ?? throw new DomainException(404, "not_found", "Kayıt bulunamadı.");
    public List<T> All<T>(string owner) where T : Document
    {
        using var cmd = Command("SELECT body FROM documents WHERE owner=$owner AND kind=$kind ORDER BY id", ("$owner", owner), ("$kind", typeof(T).Name));
        using var reader = cmd.ExecuteReader(); var items = new List<T>();
        while (reader.Read()) items.Add(JsonSerializer.Deserialize<T>(reader.GetString(0), Json)!);
        return items;
    }
    public User? FindUser(string normalizedUsername)
    {
        using var cmd=Command("SELECT body FROM documents WHERE owner=$owner AND kind='User' AND normalized=$name",("$owner",Identity),("$name",normalizedUsername));
        return cmd.ExecuteScalar() is string json?JsonSerializer.Deserialize<User>(json,Json):null;
    }
    public List<T> PatientChildren<T>(string owner,string patientId) where T:Document
    {
        using var cmd=Command("SELECT body FROM documents WHERE owner=$owner AND kind=$kind AND parent=$parent ORDER BY id",("$owner",owner),("$kind",typeof(T).Name),("$parent",patientId));
        using var reader=cmd.ExecuteReader();var result=new List<T>();while(reader.Read())result.Add(JsonSerializer.Deserialize<T>(reader.GetString(0),Json)!);return result;
    }
    public List<Appointment> Calendar(string owner,DateTimeOffset start,DateTimeOffset end)=>All<Appointment>(owner).Where(a=>a.StartAt<end&&a.EndAt>start).ToList();
    public void Put<T>(string owner, T item, DateTimeOffset now) where T : Document
    {
        if (!writable) throw new InvalidOperationException("Read transaction cannot write.");
        if (item.CreatedAt == default) item.CreatedAt = now;
        item.UpdatedAt = now; item.Etag = Guid.NewGuid().ToString("N");
        using var command = Command("""
            INSERT INTO documents(owner,kind,id,body,normalized,parent,status,category,start_at,end_at)
            VALUES($owner,$kind,$id,$body,$normalized,$parent,$status,$category,$start,$end)
            ON CONFLICT(owner,kind,id) DO UPDATE SET body=excluded.body,normalized=excluded.normalized,
              parent=excluded.parent,status=excluded.status,category=excluded.category,start_at=excluded.start_at,end_at=excluded.end_at
            """, ("$owner", owner), ("$kind", typeof(T).Name), ("$id", item.Id), ("$body", JsonSerializer.Serialize(item, Json)),
            ("$normalized", item is User u ? u.NormalizedUsername : null),
            ("$parent", item switch { PatientWarning w => w.PatientId, Appointment a => a.PatientId, Procedure p => p.PatientId, Attachment a => a.PatientId, ClinicalEvent e => e.PatientId, _ => null }),
            ("$status", item switch { PatientWarning w => w.Status, Appointment a => a.Status, Procedure p => p.Status, Attachment a => a.Status, _ => null }),
            ("$category", item switch { Procedure p => p.ProcedureCategoryId, Patient p => p.TreatmentCategoryId, _ => null }),
            ("$start", item is Appointment start ? start.StartAt.ToString("O") : null), ("$end", item is Appointment end ? end.EndAt.ToString("O") : null));
        try { command.ExecuteNonQuery(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19) { throw new DomainException(409, "duplicate", "Bu kullanıcı adı zaten kullanılıyor."); }
    }
    public long Revision(string owner) => Get<OwnerRevision>(owner, "revision")?.Revision ?? 0;
    public long Advance(string owner, DateTimeOffset now)
    {
        var guard = Get<OwnerRevision>(owner, "revision") ?? new OwnerRevision { Id = "revision" };
        guard.Revision++; Put(owner, guard, now); return guard.Revision;
    }
    public Dictionary<string,int> WarningCounts(string owner)
    {
        using var cmd=Command("SELECT parent, COUNT(*) FROM documents WHERE owner=$owner AND kind='PatientWarning' AND status='active' GROUP BY parent",("$owner",owner));
        using var reader=cmd.ExecuteReader();var counts=new Dictionary<string,int>();while(reader.Read())counts.Add(reader.GetString(0),reader.GetInt32(1));return counts;
    }
    public void DeleteExpired<T>(string owner, Func<T,bool> predicate) where T : Document
    {
        if (!writable) throw new InvalidOperationException();
        foreach (var doc in All<T>(owner).Where(predicate))
        { using var cmd = Command("DELETE FROM documents WHERE owner=$owner AND kind=$kind AND id=$id", ("$owner",owner),("$kind",typeof(T).Name),("$id",doc.Id)); cmd.ExecuteNonQuery(); }
    }
}
