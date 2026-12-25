using TeamTasks.Api.Contracts;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Tests;

public class TaskListTests : TaskApiTestBase
{
    private static readonly DateOnly Past = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-3);

    [Fact]
    public async Task Liste_sayfalara_bolunur_ve_filtrelenir()
    {
        await AddToDatabaseAsync(
            NewTask("A", Mehmet, TaskItemStatus.ToDo, Past),
            NewTask("B", Mehmet, TaskItemStatus.ToDo, Past),
            NewTask("C", Mehmet, TaskItemStatus.ToDo, Past),
            NewTask("D", Mehmet, TaskItemStatus.Done, Past),
            NewTask("E", Zeynep, TaskItemStatus.ToDo, Past));

        var page = await GetListAsync($"status=ToDo&assigneeId={Mehmet}&page=2&pageSize=2");

        Assert.Equal(["C"], page.Items.Select(t => t.Title));
        Assert.Equal((3, 2), (page.TotalCount, page.TotalPages));
    }

    [Fact]
    public async Task Geciken_filtresi_tamamlanmis_ve_suresi_gelmemis_gorevleri_getirmez()
    {
        await AddToDatabaseAsync(
            NewTask("Geciken", Mehmet, TaskItemStatus.InProgress, Past),
            NewTask("Bitmiş", Mehmet, TaskItemStatus.Done, Past),
            NewTask("Süresi var", Mehmet, TaskItemStatus.ToDo, Past.AddDays(10)));

        var page = await GetListAsync("overdue=true");

        Assert.Equal(["Geciken"], page.Items.Select(t => t.Title));
    }

    private async Task<PagedResponse<TaskResponse>> GetListAsync(string query) =>
        await ReadAsync<PagedResponse<TaskResponse>>(await SendAsync(HttpMethod.Get, $"/api/tasks?{query}", Zeynep));

    private static TaskItem NewTask(string title, int assigneeId, TaskItemStatus status, DateOnly dueDate) =>
        new() { Title = title, AssigneeId = assigneeId, Status = status, DueDate = dueDate };
}
