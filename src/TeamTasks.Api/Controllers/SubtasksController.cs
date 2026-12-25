using Microsoft.AspNetCore.Mvc;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Services;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/tasks/{taskId:int}/subtasks")]
public class SubtasksController(SubtaskService subtasks) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<SubtaskResponse>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(
        int taskId, CreateSubtaskRequest request, CancellationToken cancellationToken)
    {
        var subtask = await subtasks.CreateAsync(taskId, request, cancellationToken);

        // Alt görevin ayrı bir adresi yok; görevin detayında dönüyor.
        return CreatedAtAction(nameof(TasksController.Get), "Tasks", new { id = taskId }, subtask);
    }

    /// <summary>Alt görevin başlığını değiştirir veya tamamlandı olarak işaretler.</summary>
    [HttpPut("{id:int}")]
    public Task<SubtaskResponse> Update(
        int taskId, int id, UpdateSubtaskRequest request, CancellationToken cancellationToken) =>
        subtasks.UpdateAsync(taskId, id, request, cancellationToken);

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int taskId, int id, CancellationToken cancellationToken)
    {
        await subtasks.DeleteAsync(taskId, id, cancellationToken);
        return NoContent();
    }
}
