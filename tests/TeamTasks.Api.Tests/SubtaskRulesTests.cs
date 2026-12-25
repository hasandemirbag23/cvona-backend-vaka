using System.Net;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Tests;

public class SubtaskRulesTests : TaskApiTestBase
{
    [Fact]
    public async Task Bitmemis_alt_gorevi_olan_gorev_Done_yapilamaz()
    {
        var id = await CreateStartedTaskAsync(Mehmet);
        var first = await AddSubtaskAsync(id);
        var second = await AddSubtaskAsync(id);
        var third = await AddSubtaskAsync(id);
        await CompleteSubtaskAsync(id, first);
        await CompleteSubtaskAsync(id, second);

        await AssertRejectedAsync(
            await ChangeStatusAsync(id, TaskItemStatus.Done, Mehmet), HttpStatusCode.Conflict);

        await CompleteSubtaskAsync(id, third);
        (await ChangeStatusAsync(id, TaskItemStatus.Done, Mehmet)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Tamamlanmis_goreve_alt_gorev_eklenemez()
    {
        var id = await CreateStartedTaskAsync(Mehmet);
        (await ChangeStatusAsync(id, TaskItemStatus.Done, Mehmet)).EnsureSuccessStatusCode();

        await AssertRejectedAsync(await PostSubtaskAsync(id), HttpStatusCode.Conflict);
    }

    private Task<HttpResponseMessage> PostSubtaskAsync(int taskId) =>
        SendAsync(HttpMethod.Post, $"/api/tasks/{taskId}/subtasks", Mehmet, new { title = "Alt görev" });

    private async Task<int> AddSubtaskAsync(int taskId) =>
        (await ReadAsync<SubtaskResponse>(await PostSubtaskAsync(taskId))).Id;

    private async Task CompleteSubtaskAsync(int taskId, int subtaskId)
    {
        var response = await SendAsync(
            HttpMethod.Put,
            $"/api/tasks/{taskId}/subtasks/{subtaskId}",
            Mehmet,
            new { title = "Alt görev", isCompleted = true });
        response.EnsureSuccessStatusCode();
    }
}
