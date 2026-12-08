using System.Globalization;

namespace ToothFairy;

public static class AppointmentReminders
{
    public static DateTimeOffset? SameDayAt(Appointment appointment)
    {
        if (appointment.SameDayReminderTime is not { } value) return null;
        Rules.Require(TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time),
            "invalid_reminder_time", "Hatırlatma için geçerli bir saat seçin.");
        var local = Rules.LocalDate(appointment.StartAt).ToDateTime(time, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, Rules.Istanbul.GetUtcOffset(local)).ToUniversalTime();
    }

    public static void Validate(Appointment appointment)
    {
        Rules.Offsets(appointment.ReminderOffsetsMinutes);
        var sameDay = SameDayAt(appointment);
        Rules.Require(sameDay == null || sameDay < appointment.StartAt,
            "reminder_after_start", "Aynı gün hatırlatma saati randevu başlangıcından önce olmalıdır.");
        Rules.Require(appointment.CustomReminderAt == null || appointment.CustomReminderAt < appointment.StartAt,
            "reminder_after_start", "Özel hatırlatma tarihi ve saati randevu başlangıcından önce olmalıdır.");
    }

    public static (string Key, DateTimeOffset At, string Label)? Eligible(Appointment appointment, DateTimeOffset now)
    {
        var options = appointment.ReminderOffsetsMinutes.Select(offset =>
            (Key: offset.ToString(CultureInfo.InvariantCulture), At: appointment.StartAt.AddMinutes(-offset),
             Label: offset == 60 ? "Bir saat içinde randevu" : "Yaklaşan randevu")).ToList();
        if (SameDayAt(appointment) is { } sameDay)
            options.Add(($"sameDay:{appointment.SameDayReminderTime}", sameDay, "Bugünkü randevunuz"));
        if (appointment.CustomReminderAt is { } custom)
            options.Add(($"custom:{custom:O}", custom, "Randevu hatırlatması"));
        // Only the latest reached threshold is effective. A fixed key plus the
        // existing schedule revision preserves read/dismiss state on refresh.
        return options.Where(option => option.At <= now && now < appointment.StartAt)
            .OrderByDescending(option => option.At).ThenBy(option => option.Key, StringComparer.Ordinal)
            .Select(option => ((string Key, DateTimeOffset At, string Label)?)option).FirstOrDefault();
    }
}
