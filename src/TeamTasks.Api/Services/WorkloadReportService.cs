using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Data;

namespace TeamTasks.Api.Services;

public class WorkloadReportService(AppDbContext db, TimeProvider clock)
{
    private const int CompletionPeriodInDays = 30;

    private static readonly TimeZoneInfo TeamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public async Task<List<WorkloadResponse>> GetAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var completedAfter = now.UtcDateTime.AddDays(-CompletionPeriodInDays);

        // Son tarih saat taşımadığı için "bugün" ekibin bulunduğu yere göre belirlenir.
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, TeamTimeZone).DateTime);

        // EF Core, SQLite'ta iki zamanın farkının ortalamasını sorguya çeviremediği için SQL yazıldı.
        // LEFT JOIN sayesinde hiç görevi olmayan kullanıcılar da sonuçta yer alır.
        return await db.Database.SqlQuery<WorkloadResponse>($"""
            SELECT
                u.Id AS UserId,
                u.Name AS UserName,
                COUNT(CASE WHEN t.Status <> 'Done' THEN 1 END) AS OpenTaskCount,
                COUNT(CASE WHEN t.Status <> 'Done' AND t.DueDate < {today} THEN 1 END) AS OverdueTaskCount,
                ROUND(AVG(CASE WHEN t.Status = 'Done' AND t.CompletedAt >= {completedAfter}
                    THEN (julianday(t.CompletedAt) - julianday(t.StartedAt)) * 24 END), 2) AS AverageCompletionHours
            FROM Users u
            LEFT JOIN Tasks t ON t.AssigneeId = u.Id
            GROUP BY u.Id, u.Name
            ORDER BY u.Id
            """).ToListAsync(cancellationToken);
    }
}
