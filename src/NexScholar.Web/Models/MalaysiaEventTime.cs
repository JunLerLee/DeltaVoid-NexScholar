using System.Globalization;

namespace NexScholar.Web.Models;

public static class MalaysiaEventTime
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone(
        "MYT", TimeSpan.FromHours(8), "Malaysia Time (UTC+8)", "Malaysia Time");

    private static readonly string[] LocalInputFormats =
    [
        "yyyy-MM-dd'T'HH:mm",
        "yyyy-MM-dd'T'HH:mm:ss",
        "yyyy-MM-dd'T'HH:mm:ss.f",
        "yyyy-MM-dd'T'HH:mm:ss.ff",
        "yyyy-MM-dd'T'HH:mm:ss.fff"
    ];

    public static bool TryParseLocalInput(string? input, out DateTime malaysiaTime) =>
        DateTime.TryParseExact(input, LocalInputFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out malaysiaTime);

    // SQL Server datetime2 preserves the clock reading and returns it with an unspecified kind.
    public static DateTime AsUtc(DateTime storedUtc) => DateTime.SpecifyKind(storedUtc, DateTimeKind.Utc);

    public static DateTime ToMalaysia(DateTime storedUtc) => TimeZoneInfo.ConvertTimeFromUtc(AsUtc(storedUtc), Zone);

    public static string Format(DateTime storedUtc) =>
        ToMalaysia(storedUtc).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static DateTime? ToUtc(DateTime? malaysiaTime)
    {
        if (malaysiaTime is not DateTime local || local.Kind != DateTimeKind.Unspecified
            || local.Ticks < Zone.BaseUtcOffset.Ticks)
        {
            return null;
        }

        return TimeZoneInfo.ConvertTimeToUtc(local, Zone);
    }

    public static DateTime ToStoredUtc(DateTime malaysiaTime, DateTime previousUtc)
    {
        // A datetime-local input can round-trip milliseconds. Keep any finer stored precision on unchanged fields.
        var previousLocalTicks = ToMalaysia(previousUtc).Ticks;
        if (malaysiaTime.Ticks == previousLocalTicks - previousLocalTicks % TimeSpan.TicksPerMillisecond)
        {
            return AsUtc(previousUtc);
        }

        return ToUtc(malaysiaTime)!.Value;
    }
}
