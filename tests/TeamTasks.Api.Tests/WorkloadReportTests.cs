using TeamTasks.Api.Contracts;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Tests;

public class WorkloadReportTests : TaskApiTestBase
{
    // Testin sonucu çalıştığı saate bağlı olmasın diye tarihler bugünden birkaç gün uzakta.
    private static readonly DateOnly Past = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-3);
    private static readonly DateOnly Future = Past.AddDays(10);

    [Fact]
    public async Task Gorevi_olmayan_kullanicilar_da_raporda_yer_alir()
    {
        var report = await GetReportAsync();

        Assert.Equal([1, 2, 3, 4], report.Select(r => r.UserId));
        Assert.All(report, r => Assert.Equal((0, 0, null), (r.OpenTaskCount, r.OverdueTaskCount, r.AverageCompletionHours)));
    }

    [Fact]
    public async Task Tamamlanmis_gorev_acik_veya_geciken_sayilmaz()
    {
        await AddToDatabaseAsync(
            NewTask(TaskItemStatus.ToDo, Past),
            NewTask(TaskItemStatus.InProgress, Past),
            NewTask(TaskItemStatus.ToDo, Future),
            CompletedTask(daysAgo: 1, hours: 5));

        var mehmet = (await GetReportAsync()).Single(r => r.UserId == Mehmet);

        Assert.Equal(3, mehmet.OpenTaskCount);
        Assert.Equal(2, mehmet.OverdueTaskCount);
    }

    [Fact]
    public async Task Ortalama_yalnizca_son_30_gunde_tamamlananlardan_hesaplanir()
    {
        await AddToDatabaseAsync(
            CompletedTask(daysAgo: 1, hours: 10),
            CompletedTask(daysAgo: 29, hours: 20),
            CompletedTask(daysAgo: 31, hours: 500));

        var mehmet = (await GetReportAsync()).Single(r => r.UserId == Mehmet);

        Assert.Equal(15, mehmet.AverageCompletionHours);
    }

    private async Task<List<WorkloadResponse>> GetReportAsync() =>
        await ReadAsync<List<WorkloadResponse>>(await SendAsync(HttpMethod.Get, "/api/reports/workload", Zeynep));

    private static TaskItem NewTask(TaskItemStatus status, DateOnly dueDate) =>
        new() { Title = "Görev", AssigneeId = Mehmet, Status = status, DueDate = dueDate };

    private static TaskItem CompletedTask(int daysAgo, int hours)
    {
        var task = NewTask(TaskItemStatus.Done, Past);
        task.CompletedAt = DateTime.UtcNow.AddDays(-daysAgo);
        task.StartedAt = task.CompletedAt.Value.AddHours(-hours);
        return task;
    }
}
