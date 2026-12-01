namespace ChampHeart.MVC.Models;

// The API stores and returns times in UTC; the clinic works in Toronto time
public static class ClinicTime
{
    private static readonly TimeZoneInfo ClinicTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    // Convert a UTC time from the API to clinic time for display
    public static DateTime ToLocal(DateTime utcTime)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.SpecifyKind(utcTime, DateTimeKind.Utc), ClinicTimeZone);
    }

    // Today's date in clinic time
    public static DateOnly Today()
    {
        return DateOnly.FromDateTime(ToLocal(DateTime.UtcNow));
    }
}
