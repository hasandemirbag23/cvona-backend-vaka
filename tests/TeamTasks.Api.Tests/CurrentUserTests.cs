using System.Net;

namespace TeamTasks.Api.Tests;

public class CurrentUserTests : TaskApiTestBase
{
    [Theory]
    [InlineData(null)]
    [InlineData(99)]
    public async Task Kullanici_belirtilmemisse_veya_bulunamazsa_istek_reddedilir(int? userId)
    {
        await AssertRejectedAsync(
            await SendAsync(HttpMethod.Get, "/api/tasks", userId), HttpStatusCode.Unauthorized);
    }
}
