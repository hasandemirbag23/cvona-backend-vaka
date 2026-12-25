using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Data;
using TeamTasks.Api.Entities;
using TeamTasks.Api.Errors;

namespace TeamTasks.Api.Services;

public class SubtaskService(AppDbContext db)
{
    public async Task<SubtaskResponse> CreateAsync(
        int taskId, CreateSubtaskRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginWriteAsync(cancellationToken);

        await EnsureTaskIsOpenAsync(taskId, cancellationToken);

        var subtask = new Subtask { TaskId = taskId, Title = request.Title!.Trim() };
        db.Subtasks.Add(subtask);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToResponse(subtask);
    }

    public async Task<SubtaskResponse> UpdateAsync(
        int taskId, int id, UpdateSubtaskRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginWriteAsync(cancellationToken);

        await EnsureTaskIsOpenAsync(taskId, cancellationToken);
        var subtask = await FindAsync(taskId, id, cancellationToken);

        subtask.Title = request.Title!.Trim();
        subtask.IsCompleted = request.IsCompleted!.Value;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToResponse(subtask);
    }

    public async Task DeleteAsync(int taskId, int id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginWriteAsync(cancellationToken);

        await EnsureTaskIsOpenAsync(taskId, cancellationToken);
        var subtask = await FindAsync(taskId, id, cancellationToken);

        db.Subtasks.Remove(subtask);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    // Tamamlanan göreve yeni alt görev eklenebilseydi, Done durumunda bitmemiş alt görevi olan bir görev oluşurdu.
    private async Task EnsureTaskIsOpenAsync(int taskId, CancellationToken cancellationToken)
    {
        var task = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken)
            ?? throw ApiException.TaskNotFound(taskId);

        if (task.Status == TaskItemStatus.Done)
        {
            throw ApiException.Conflict("Tamamlanmış görevin alt görevleri değiştirilemez.");
        }
    }

    private async Task<Subtask> FindAsync(int taskId, int id, CancellationToken cancellationToken) =>
        await db.Subtasks.FirstOrDefaultAsync(s => s.Id == id && s.TaskId == taskId, cancellationToken)
        ?? throw ApiException.NotFound($"{taskId} numaralı görevin {id} numaralı alt görevi bulunamadı.");

    private static SubtaskResponse ToResponse(Subtask subtask) =>
        new(subtask.Id, subtask.Title, subtask.IsCompleted);
}
