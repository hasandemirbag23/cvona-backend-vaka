using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Data;

/// <summary>
/// Raporun hızını ölçmek için örnek görevler ekler. Aktif görev sınırına bilerek uymaz.
/// </summary>
public static class SampleData
{
    public const int TaskCount = 10_000;

    private const int UserCount = 4;

    public static async Task AddAsync(AppDbContext db)
    {
        // Sabit başlangıç değeri, her çalıştırmada aynı dağılımı verir.
        var random = new Random(2026);
        var now = DateTime.UtcNow;

        var tasks = Enumerable.Range(1, TaskCount).Select(i => CreateTask(i, random, now)).ToList();

        await using var transaction = await db.BeginWriteAsync(CancellationToken.None);

        db.Tasks.AddRange(tasks);
        await db.SaveChangesAsync();

        // Geçmiş kayıtları görevlerin numarasına ihtiyaç duyduğu için sonra eklenir.
        db.StatusChanges.AddRange(tasks.SelectMany(CreateHistory));
        await db.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    private static TaskItem CreateTask(int number, Random random, DateTime now)
    {
        var task = new TaskItem
        {
            Title = $"Örnek görev {number}",
            AssigneeId = random.Next(1, UserCount + 1),
            Priority = (TaskPriority)random.Next(3),
            DueDate = DateOnly.FromDateTime(now).AddDays(random.Next(-30, 60)),
            Status = random.Next(10) switch
            {
                < 3 => TaskItemStatus.ToDo,
                < 4 => TaskItemStatus.InProgress,
                _ => TaskItemStatus.Done
            }
        };

        if (task.Status == TaskItemStatus.InProgress)
        {
            task.StartedAt = now.AddHours(-random.Next(1, 240));
        }
        else if (task.Status == TaskItemStatus.Done)
        {
            task.CompletedAt = now.AddHours(-random.Next(1, 180 * 24));
            task.StartedAt = task.CompletedAt.Value.AddHours(-random.Next(1, 240));
        }

        return task;
    }

    private static IEnumerable<StatusChange> CreateHistory(TaskItem task)
    {
        if (task.StartedAt is not null)
        {
            yield return CreateChange(task, TaskItemStatus.ToDo, TaskItemStatus.InProgress, task.StartedAt.Value);
        }

        if (task.CompletedAt is not null)
        {
            yield return CreateChange(task, TaskItemStatus.InProgress, TaskItemStatus.Done, task.CompletedAt.Value);
        }
    }

    private static StatusChange CreateChange(TaskItem task, TaskItemStatus from, TaskItemStatus to, DateTime at) =>
        new() { TaskId = task.Id, FromStatus = from, ToStatus = to, ChangedById = task.AssigneeId, ChangedAt = at };
}
