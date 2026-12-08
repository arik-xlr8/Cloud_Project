using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ToothFairy;

public abstract class Document
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Etag { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}
public sealed class Patient : Document
{
    public string DisplayName { get; set; } = "";
    public string SearchName { get; set; } = "";
    public Contact? Contact { get; set; }
    public string TreatmentStartDate { get; set; } = "";
    public string TreatmentCategoryId { get; set; } = "";
    public string TreatmentStatus { get; set; } = "active";
    public string? ClinicalNotes { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
}
public sealed record Contact(string? Phone, string? Email);
public sealed class Category : Document
{
    public string Kind { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsSystem { get; set; }
    public bool IsFallback { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
}
public sealed class Preferences : Document
{
    public string Locale { get; set; } = "tr-TR";
    public string TimeZone { get; set; } = "Europe/Istanbul";
    public int[] DefaultReminderOffsetsMinutes { get; set; } = [1440, 60];
}
public sealed class PatientWarning : Document
{
    public string PatientId { get; set; } = "";
    public string Category { get; set; } = "";
    public string? CustomReason { get; set; }
    public string? Note { get; set; }
    public string Status { get; set; } = "active";
    public DateTimeOffset? WithdrawnAt { get; set; }
    public string? WithdrawalReason { get; set; }
}
public sealed class Appointment : Document
{
    public string PatientId { get; set; } = "";
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
    public int DurationMinutes { get; set; }
    public string Purpose { get; set; } = "";
    public string? Notes { get; set; }
    public string Status { get; set; } = "planned";
    public int[] ReminderOffsetsMinutes { get; set; } = [1440, 60];
    public string? SameDayReminderTime { get; set; }
    public DateTimeOffset? CustomReminderAt { get; set; }
    public int ScheduleRevision { get; set; } = 1;
}
public sealed class Procedure : Document
{
    public string PatientId { get; set; } = "";
    public string? AppointmentId { get; set; }
    public string ProcedureCategoryId { get; set; } = "";
    public string Scope { get; set; } = "wholeMouth";
    public int[] SelectedTeeth { get; set; } = [];
    public string PlannedDate { get; set; } = "";
    public DateTimeOffset? CompletedAt { get; set; }
    public string Status { get; set; } = "planned";
    public string? ClinicalNotes { get; set; }
    public Review Review { get; set; } = new();
}
public sealed class Review
{
    public bool Pending { get; set; }
    public string? CycleId { get; set; }
    public DateTimeOffset? RequestedAt { get; set; }
    public DateTimeOffset? LastShownAt { get; set; }
}
public sealed class ClinicalEvent : Document
{
    public string PatientId { get; set; } = "";
    public string ProcedureId { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Action { get; set; } = "";
    public string? CycleId { get; set; }
    public string? Notes { get; set; }
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }
    public DateTimeOffset? PreviousCompletedAt { get; set; }
    public DateTimeOffset? NewCompletedAt { get; set; }
    public string RecordedBy { get; set; } = "orthodontist";
}
// Inactive Phase 2 legacy document. Retain its type name for existing SQLite rows;
// no API, calculation, reminder or new seed exposes these records.
public sealed class Quota : Document
{
    public string Name { get; set; } = "";
    public string ProcedureCategoryId { get; set; } = "";
    public int TargetQuantity { get; set; }
    public string StartDate { get; set; } = "";
    public string Deadline { get; set; } = "";
    public int Revision { get; set; } = 1;
    public DateTimeOffset? ArchivedAt { get; set; }
}
public sealed class ReminderState : Document
{
    public DateTimeOffset? ReadAt { get; set; }
    public DateTimeOffset? DismissedAt { get; set; }
}
public sealed class Attachment : Document
{
    public string PatientId { get; set; } = "";
    public string? ProcedureId { get; set; }
    public string Category { get; set; } = "other";
    public string ContentType { get; set; } = "";
    public long SizeBytes { get; set; }
    public string Status { get; set; } = "processing";
    public DateTimeOffset? DeletedAt { get; set; }
    public string? ErrorCode { get; set; }
    public string ProcessingProvider { get; set; } = "local";
    public string? OriginalVersion {get;set;}
    public string? ThumbnailVersion {get;set;}
}
public sealed class User : Document
{
    public string Username { get; set; } = "";
    public string NormalizedUsername { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "Orthodontist";
    public bool IsActive { get; set; } = true;
    public string PasswordHash { get; set; } = "";
    public long SecurityVersion { get; set; } = 1;
    public DateTimeOffset EntraValidAfter {get;set;}=DateTimeOffset.UnixEpoch;
    public bool MustChangePassword { get; set; }
    public bool DemoCredential { get; set; }
    public DateTimeOffset? TemporaryPasswordExpiresAt { get; set; }
    public int FailedLocalAttempts { get; set; }
    public DateTimeOffset? LockoutEndAt { get; set; }
}
public sealed class AppSession : Document
{
    public string UserId { get; set; } = "";
    public long UserSecurityVersion { get; set; }
    public DateTimeOffset IdleExpiresAt { get; set; }
    public DateTimeOffset AbsoluteExpiresAt { get; set; }
    public DateTimeOffset? RecentLocalProofAt { get; set; }
    public bool Revoked { get; set; }
    public string AuthMethod { get; set; } = "local";
    public string Transport {get;set;}="cookie";
    public DateTimeOffset? AccessExpiresAt {get;set;}
    public string? FamilyId {get;set;}
    public string? EntraSubject {get;set;}
}
public sealed class SessionFamily : Document { public bool Revoked {get;set;} }
public sealed class RefreshGrant : Document
{
    public string SessionId {get;set;}="";
    public string FamilyId {get;set;}="";
    public bool Used {get;set;}
    public DateTimeOffset ExpiresAt {get;set;}
}
public sealed class ExternalIdentityLink : Document { public string UserId {get;set;}=""; }
public sealed class SecurityAudit : Document
{
    public string? ActorId { get; set; }
    public string? TargetId { get; set; }
    public string Action { get; set; } = "";
    public string Outcome { get; set; } = "success";
}
public sealed class RateBucket : Document { public int Count { get; set; } public DateTimeOffset ExpiresAt { get; set; } }
public sealed class CommandReceipt : Document
{
    public string RequestHash { get; set; } = "";
    public string ResourceId { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
}
public sealed class OwnerRevision : Document { public long Revision { get; set; } }

public sealed class DomainException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;
}
public static partial class Rules
{
    public static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    public static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    public static string Normalize(string value) => Spaces().Replace(value.Normalize(NormalizationForm.FormC).Trim(), " ").ToLower(Turkish);
    public static string Username(string value)
    {
        var result = value.Normalize(NormalizationForm.FormC).Trim().ToLower(Turkish);
        Require(result.Length is >= 3 and <= 64 && result.All(c => char.IsLetterOrDigit(c) || c is '.' or '_' or '-'), "invalid_username", "Kullanıcı adı 3–64 harf, rakam, nokta, tire veya alt çizgi içermelidir.");
        return result;
    }
    public static void Require(bool condition, string code = "validation", string message = "Alanları kontrol edin.", int status = 400)
    { if (!condition) throw new DomainException(status, code, message); }
    public static string Text(string? value, int min, int max, string label)
    {
        var result = value?.Trim() ?? "";
        Require(result.Length >= min && result.Length <= max, "validation", $"{label}: {min}–{max} karakter olmalıdır.");
        return result;
    }
    public static string? Optional(string? value, int max) => string.IsNullOrWhiteSpace(value) ? null : Text(value, 1, max, "Açıklama");
    public static DateOnly Date(string value)
    {
        Require(DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date), "invalid_date", "Geçerli bir tarih girin.");
        return date;
    }
    public static DateOnly LocalDate(DateTimeOffset time) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time, Istanbul).DateTime);
    public static DateTimeOffset Instant(string value)
    {
        Require(OffsetSuffix().IsMatch(value) && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out _), "invalid_time", "Saat dilimi içeren geçerli tarih ve saat girin.");
        return DateTimeOffset.Parse(value, CultureInfo.InvariantCulture).ToUniversalTime();
    }
    public static void Offsets(int[] offsets) => Require(offsets.Length <= 2 && offsets.Distinct().Count() == offsets.Length && offsets.All(x => x is 60 or 1440), "invalid_offsets", "Hatırlatıcı aralığı 1 saat veya 1 gün olmalıdır.");
    public static void Teeth(string scope, int[] teeth) => Require(scope == "wholeMouth" ? teeth.Length == 0 : scope == "selectedTeeth" && teeth.Length is >= 1 and <= 32 && teeth.Distinct().Count() == teeth.Length && teeth.All(t => t / 10 is >= 1 and <= 4 && t % 10 is >= 1 and <= 8), "invalid_tooth_selection", "Geçerli dişleri seçin veya tüm ağız seçeneğini kullanın.");
    public static void Match(Document document, string? etag)
    {
        Require(!string.IsNullOrWhiteSpace(etag), "precondition_required", "Güncel kaydı yükleyin.", 428);
        Require(document.Etag == etag?.Trim('"'), "stale_record", "Bu kayıt değişti. Güncel kaydı yükleyin.", 412);
    }
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
    [GeneratedRegex(@"(?:Z|[+-]\d{2}:\d{2})$", RegexOptions.IgnoreCase)] private static partial Regex OffsetSuffix();
}
