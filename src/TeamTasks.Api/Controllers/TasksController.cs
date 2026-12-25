using Microsoft.AspNetCore.Mvc;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Services;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/tasks")]
public class TasksController(TaskService tasks, TaskStatusService statuses) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<TaskResponse>> GetList(
        [FromQuery] TaskListQuery query, CancellationToken cancellationToken) =>
        tasks.GetListAsync(query, cancellationToken);

    [HttpGet("{id:int}")]
    public Task<TaskDetailResponse> Get(int id, CancellationToken cancellationToken) =>
        tasks.GetAsync(id, cancellationToken);

    [HttpPost]
    [ProducesResponseType<TaskDetailResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(SaveTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await tasks.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
    }

    [HttpPut("{id:int}")]
    public Task<TaskDetailResponse> Update(
        int id, SaveTaskRequest request, CancellationToken cancellationToken) =>
        tasks.UpdateAsync(id, request, cancellationToken);

    /// <summary>Görevi bir sonraki duruma taşır.</summary>
    [HttpPut("{id:int}/status")]
    public async Task<TaskDetailResponse> ChangeStatus(
        int id, ChangeStatusRequest request, CancellationToken cancellationToken)
    {
        await statuses.ChangeAsync(id, request.Status!.Value, cancellationToken);
        return await tasks.GetAsync(id, cancellationToken);
    }

    /// <summary>Görevin durum değişikliklerini eskiden yeniye döner.</summary>
    [HttpGet("{id:int}/history")]
    public Task<List<StatusChangeResponse>> GetHistory(int id, CancellationToken cancellationToken) =>
        statuses.GetHistoryAsync(id, cancellationToken);

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await tasks.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
