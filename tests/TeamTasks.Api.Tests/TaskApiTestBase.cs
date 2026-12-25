using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using TeamTasks.Api.Auth;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Data;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Tests;

/// <summary>Her test kendi boş veritabanıyla çalışır; istekler gerçek API'ye HTTP üzerinden gider.</summary>
public abstract class TaskApiTestBase : IAsyncLifetime
{
    protected const int Ayse = 1;
    protected const int Mehmet = 2;
    protected const int Zeynep = 3;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ApiFactory _factory = new();
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    protected Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, int? userId, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);

        if (userId is not null)
        {
            request.Headers.Add(CurrentUserMiddleware.HeaderName, userId.ToString());
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: Json);
        }

        return _client.SendAsync(request);
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    /// <summary>API üzerinden oluşturulamayan verileri (örneğin geçmiş tarihli görevler) doğrudan ekler.</summary>
    protected async Task AddToDatabaseAsync(params TaskItem[] tasks)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Tasks.AddRange(tasks);
        await db.SaveChangesAsync();
    }

    protected async Task<int> CreateTaskAsync(int assigneeId)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/tasks", Ayse, NewTask(assigneeId));
        return (await ReadAsync<TaskDetailResponse>(response)).Id;
    }

    protected async Task<int> CreateStartedTaskAsync(int assigneeId)
    {
        var id = await CreateTaskAsync(assigneeId);
        (await ChangeStatusAsync(id, TaskItemStatus.InProgress, assigneeId)).EnsureSuccessStatusCode();
        return id;
    }

    protected Task<HttpResponseMessage> AssignAsync(int taskId, int assigneeId) =>
        SendAsync(HttpMethod.Put, $"/api/tasks/{taskId}", Ayse, NewTask(assigneeId));

    protected Task<HttpResponseMessage> ChangeStatusAsync(int taskId, TaskItemStatus status, int userId) =>
        SendAsync(HttpMethod.Put, $"/api/tasks/{taskId}/status", userId, new { status });

    protected async Task<TaskDetailResponse> GetTaskAsync(int taskId) =>
        await ReadAsync<TaskDetailResponse>(await SendAsync(HttpMethod.Get, $"/api/tasks/{taskId}", Ayse));

    /// <summary>İsteğin beklenen kodla ve nedeni anlatan bir açıklamayla reddedildiğini doğrular.</summary>
    protected static async Task AssertRejectedAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("detail").GetString()));
    }

    private static object NewTask(int assigneeId) =>
        new { title = "Görev", assigneeId, priority = TaskPriority.Medium, dueDate = "2027-01-15" };
}
