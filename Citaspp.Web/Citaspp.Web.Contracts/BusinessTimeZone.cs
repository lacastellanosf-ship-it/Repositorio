namespace Citaspp.Web.Contracts;

public static class BusinessTimeZone
{
    public const string Id = "Europe/Madrid";

    private static readonly TimeZoneInfo TimeZone = TimeZoneInfo.FindSystemTimeZoneById(Id);

    public static DateTime LocalNow
        => TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, TimeZone).DateTime;

    public static DateOnly Today
        => DateOnly.FromDateTime(LocalNow);

    public static DateTime ToLocalDateTime(DateTimeOffset value)
        => TimeZoneInfo.ConvertTime(value, TimeZone).DateTime;

    public static DateTimeOffset FromLocalDateTime(DateTime value)
    {
        var local = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
        var utc = TimeZoneInfo.ConvertTimeToUtc(local, TimeZone);
        return new DateTimeOffset(utc);
    }
}
