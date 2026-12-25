using System.Net;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Tests;

public class ConcurrentStartTests : TaskApiTestBase
{
    [Fact]
    public async Task Ayni_anda_gelen_istekler_aktif_gorev_sinirini_asamaz()
    {
        await CreateStartedTaskAsync(Mehmet);
        await CreateStartedTaskAsync(Mehmet);

        // Çakışma ihtimali artsın diye iki yerine altı görev aynı anda başlatılıyor.
        var waiting = new List<int>();
        for (var i = 0; i < 6; i++)
        {
            waiting.Add(await CreateTaskAsync(Mehmet));
        }

        var responses = await Task.WhenAll(waiting.Select((id, i) =>
            Task.Run(() => ChangeStatusAsync(id, TaskItemStatus.InProgress, i % 2 == 0 ? Mehmet : Ayse))));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }
}
