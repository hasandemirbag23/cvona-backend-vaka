using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Auth;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Data;
using TeamTasks.Api.Entities;
using TeamTasks.Api.Errors;

namespace TeamTasks.Api.Services;

public class TaskStatusService(AppDbContext db, TaskRules rules, CurrentUser currentUser, TimeProvider clock)
{
    public async Task ChangeAsync(int taskId, TaskItemStatus newStatus, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginWriteAsync(cancellationToken);

        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken)
            ?? throw ApiException.TaskNotFound(taskId);

        TaskRules.EnsureCanChangeStatus(task, currentUser.User);
        TaskRules.EnsureIsNextStatus(task, newStatus);

        var now = clock.GetUtcNow().UtcDateTime;

        if (newStatus == TaskItemStatus.InProgress)
        {
            await rules.EnsureCanTakeActiveTaskAsync(task.AssigneeId, cancellationToken);
            task.StartedAt = now;
        }
        else
        {
            await rules.EnsureSubtasksCompletedAsync(taskId, cancellationToken);
            task.CompletedAt = now;
        }

        db.StatusChanges.Add(new StatusChange
        {
            TaskId = taskId,
            FromStatus = task.Status,
            ToStatus = newStatus,
            ChangedById = currentUser.User.Id,
            ChangedAt = now
        });
        task.Status = newStatus;

        // Yeni durum ve geçmiş kaydı birlikte yazılır; biri olmadan diğeri kaydedilmez.
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<List<StatusChangeResponse>> GetHistoryAsync(int taskId, CancellationToken cancellationToken)
    {
        if (!await db.Tasks.AnyAsync(t => t.Id == taskId, cancellationToken))
        {
            throw ApiException.TaskNotFound(taskId);
        }

        return await db.StatusChanges
            .Where(c => c.TaskId == taskId)
            .OrderBy(c => c.Id)
            .Select(c => new StatusChangeResponse(
                c.FromStatus, c.ToStatus, c.ChangedById, c.ChangedBy.Name, c.ChangedAt))
            .ToListAsync(cancellationToken);
    }
}
