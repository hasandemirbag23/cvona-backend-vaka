namespace TeamTasks.Api.Services;

/// <summary>Son tarih saat taşımadığı için "bugün" ekibin bulunduğu yere göre belirlenir.</summary>
public class TeamCalendar(TimeProvider clock)
{
    private static readonly TimeZoneInfo TeamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public DateOnly Today =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TeamTimeZone).DateTime);
}
