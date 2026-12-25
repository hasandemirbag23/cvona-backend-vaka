using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Data;
using TeamTasks.Api.Entities;
using TeamTasks.Api.Errors;

namespace TeamTasks.Api.Services;

/// <summary>Görevlerin iş kuralları. Kurala uymayan istek ApiException ile reddedilir.</summary>
public class TaskRules(AppDbContext db)
{
    public const int MaxActiveTasksPerUser = 3;

    /// <summary>Durumu yalnızca görevin atandığı kişi veya bir yönetici değiştirebilir.</summary>
    public static void EnsureCanChangeStatus(TaskItem task, User user)
    {
        if (user.Id != task.AssigneeId && user.Role != UserRole.Manager)
        {
            throw ApiException.Forbidden("Görevin durumunu yalnızca atanan kişi veya bir yönetici değiştirebilir.");
        }
    }

    /// <summary>Durum ToDo → InProgress → Done sırasıyla, birer adım ilerler.</summary>
    public static void EnsureIsNextStatus(TaskItem task, TaskItemStatus newStatus)
    {
        TaskItemStatus? next = task.Status switch
        {
            TaskItemStatus.ToDo => TaskItemStatus.InProgress,
            TaskItemStatus.InProgress => TaskItemStatus.Done,
            _ => null
        };

        if (next is null)
        {
            throw ApiException.Conflict("Tamamlanmış görevin durumu değiştirilemez.");
        }

        if (newStatus != next)
        {
            throw ApiException.Conflict(
                $"{task.Status} durumundaki görev yalnızca {next} durumuna geçebilir, {newStatus} yapılamaz.");
        }
    }

    /// <summary>Tamamlanmamış alt görevi olan görev Done yapılamaz.</summary>
    public async Task EnsureSubtasksCompletedAsync(int taskId, CancellationToken cancellationToken)
    {
        var openCount = await db.Subtasks
            .CountAsync(s => s.TaskId == taskId && !s.IsCompleted, cancellationToken);

        if (openCount > 0)
        {
            throw ApiException.Conflict($"Görevin tamamlanmamış {openCount} alt görevi var.");
        }
    }

    /// <summary>
    /// Bir kullanıcının aynı anda en fazla 3 görevi InProgress olabilir. Hem görev başlatılırken
    /// hem de başlamış bir görev başka birine atanırken kontrol edilir.
    /// </summary>
    public async Task EnsureCanTakeActiveTaskAsync(int userId, CancellationToken cancellationToken)
    {
        var activeCount = await db.Tasks
            .CountAsync(t => t.AssigneeId == userId && t.Status == TaskItemStatus.InProgress, cancellationToken);

        if (activeCount >= MaxActiveTasksPerUser)
        {
            throw ApiException.Conflict(
                $"Atanan kişinin zaten {activeCount} aktif görevi var; en fazla {MaxActiveTasksPerUser} olabilir.");
        }
    }
}
