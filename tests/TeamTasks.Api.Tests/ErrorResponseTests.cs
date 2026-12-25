using System.Net;

namespace TeamTasks.Api.Tests;

public class ErrorResponseTests : TaskApiTestBase
{
    [Theory]
    [InlineData("GET", "/api/olmayan-adres", HttpStatusCode.NotFound)]
    [InlineData("PATCH", "/api/tasks", HttpStatusCode.MethodNotAllowed)]
    public async Task Adres_hatalari_da_nedeni_anlatan_cevap_doner(string method, string url, HttpStatusCode expected)
    {
        await AssertRejectedAsync(await SendAsync(new HttpMethod(method), url, Mehmet), expected);
    }
}
