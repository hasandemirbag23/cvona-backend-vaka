using System.Net;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Tests;

public class ActiveTaskLimitTests : TaskApiTestBase
{
    [Theory]
    [InlineData(Mehmet)]
    [InlineData(Ayse)]
    public async Task Dorduncu_gorev_baslatilamaz(int userId)
    {
        var first = await CreateStartedTaskAsync(userId);
        await CreateStartedTaskAsync(userId);
        await CreateStartedTaskAsync(userId);
        var fourth = await CreateTaskAsync(userId);

        await AssertRejectedAsync(
            await ChangeStatusAsync(fourth, TaskItemStatus.InProgress, userId), HttpStatusCode.Conflict);

        (await ChangeStatusAsync(first, TaskItemStatus.Done, userId)).EnsureSuccessStatusCode();
        (await ChangeStatusAsync(fourth, TaskItemStatus.InProgress, userId)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Sinir_atanan_kisi_degistirilerek_asilamaz()
    {
        await CreateStartedTaskAsync(Mehmet);
        await CreateStartedTaskAsync(Mehmet);
        await CreateStartedTaskAsync(Mehmet);
        var started = await CreateStartedTaskAsync(Zeynep);
        var waiting = await CreateTaskAsync(Zeynep);

        await AssertRejectedAsync(await AssignAsync(started, Mehmet), HttpStatusCode.Conflict);
        Assert.Equal(Zeynep, (await GetTaskAsync(started)).AssigneeId);

        // Başlamamış görev sınıra dahil olmadığı için atanabilir.
        (await AssignAsync(waiting, Mehmet)).EnsureSuccessStatusCode();
    }
}
