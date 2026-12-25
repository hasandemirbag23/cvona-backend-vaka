using System.Net;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Tests;

public class TaskStatusRulesTests : TaskApiTestBase
{
    [Fact]
    public async Task Durum_sirayla_ilerler_ve_her_degisiklik_kaydedilir()
    {
        var id = await CreateTaskAsync(Mehmet);

        (await ChangeStatusAsync(id, TaskItemStatus.InProgress, Mehmet)).EnsureSuccessStatusCode();
        (await ChangeStatusAsync(id, TaskItemStatus.Done, Ayse)).EnsureSuccessStatusCode();

        var response = await SendAsync(HttpMethod.Get, $"/api/tasks/{id}/history", Zeynep);
        var history = await ReadAsync<List<StatusChangeResponse>>(response);

        Assert.Equal(
            [(TaskItemStatus.ToDo, TaskItemStatus.InProgress, Mehmet), (TaskItemStatus.InProgress, TaskItemStatus.Done, Ayse)],
            history.Select(c => (c.FromStatus, c.ToStatus, c.ChangedById)));
        Assert.All(history, c => Assert.Equal(DateTime.UtcNow, c.ChangedAt, TimeSpan.FromMinutes(1)));
    }

    [Fact]
    public async Task ToDo_gorev_dogrudan_Done_yapilamaz()
    {
        var id = await CreateTaskAsync(Mehmet);

        await AssertRejectedAsync(
            await ChangeStatusAsync(id, TaskItemStatus.Done, Mehmet), HttpStatusCode.Conflict);

        Assert.Equal(TaskItemStatus.ToDo, (await GetTaskAsync(id)).Status);
    }

    [Fact]
    public async Task Gorev_geri_tasinamaz()
    {
        var id = await CreateStartedTaskAsync(Mehmet);

        await AssertRejectedAsync(
            await ChangeStatusAsync(id, TaskItemStatus.ToDo, Mehmet), HttpStatusCode.Conflict);

        (await ChangeStatusAsync(id, TaskItemStatus.Done, Mehmet)).EnsureSuccessStatusCode();

        await AssertRejectedAsync(
            await ChangeStatusAsync(id, TaskItemStatus.InProgress, Mehmet), HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Durumu_atanan_kisi_ve_yonetici_disinda_kimse_degistiremez()
    {
        var id = await CreateTaskAsync(Mehmet);

        await AssertRejectedAsync(
            await ChangeStatusAsync(id, TaskItemStatus.InProgress, Zeynep), HttpStatusCode.Forbidden);

        (await ChangeStatusAsync(id, TaskItemStatus.InProgress, Ayse)).EnsureSuccessStatusCode();
    }
}
