using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Data;
using TeamTasks.Api.Entities;
using TeamTasks.Api.Errors;

namespace TeamTasks.Api.Services;

public class TaskService(AppDbContext db, TaskRules rules, TeamCalendar calendar)
{
    public async Task<PagedResponse<TaskResponse>> GetListAsync(
        TaskListQuery query, CancellationToken cancellationToken)
    {
        var tasks = db.Tasks.AsQueryable();

        if (query.Status is not null)
        {
            tasks = tasks.Where(t => t.Status == query.Status);
        }

        if (query.AssigneeId is not null)
        {
            tasks = tasks.Where(t => t.AssigneeId == query.AssigneeId);
        }

        if (query.Overdue)
        {
            var today = calendar.Today;
            tasks = tasks.Where(t => t.DueDate < today && t.Status != TaskItemStatus.Done);
        }

        var totalCount = await tasks.CountAsync(cancellationToken);

        // Son tarihi aynı olan görevler sayfalar arasında yer değiştirmesin diye Id de sıralamada.
        var items = await tasks
            .OrderBy(t => t.DueDate)
            .ThenBy(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(TaskResponse.FromTask)
            .ToListAsync(cancellationToken);

        return new PagedResponse<TaskResponse>(items, query.Page, query.PageSize, totalCount);
    }

    public async Task<TaskDetailResponse> GetAsync(int id, CancellationToken cancellationToken) =>
        await db.Tasks
            .Where(t => t.Id == id)
            .Select(TaskDetailResponse.FromTask)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw ApiException.TaskNotFound(id);

    public async Task<TaskDetailResponse> CreateAsync(SaveTaskRequest request, CancellationToken cancellationToken)
    {
        await EnsureAssigneeExistsAsync(request.AssigneeId!.Value, cancellationToken);

        var task = new TaskItem { Title = request.Title! };
        Apply(request, task);

        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);

        return await GetAsync(task.Id, cancellationToken);
    }

    public async Task<TaskDetailResponse> UpdateAsync(
        int id, SaveTaskRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginWriteAsync(cancellationToken);

        var task = await FindAsync(id, cancellationToken);
        var assigneeId = request.AssigneeId!.Value;
        await EnsureAssigneeExistsAsync(assigneeId, cancellationToken);

        if (task.Status == TaskItemStatus.InProgress && task.AssigneeId != assigneeId)
        {
            await rules.EnsureCanTakeActiveTaskAsync(assigneeId, cancellationToken);
        }

        Apply(request, task);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await GetAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginWriteAsync(cancellationToken);

        var task = await FindAsync(id, cancellationToken);

        db.Tasks.Remove(task);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static void Apply(SaveTaskRequest request, TaskItem task)
    {
        task.Title = request.Title!.Trim();
        task.Description = request.Description;
        task.AssigneeId = request.AssigneeId!.Value;
        task.Priority = request.Priority!.Value;
        task.DueDate = request.DueDate!.Value;
    }

    private async Task<TaskItem> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.Tasks.FirstOrDefaultAsync(t => t.Id == id, cancellationToken)
        ?? throw ApiException.TaskNotFound(id);

    private async Task EnsureAssigneeExistsAsync(int userId, CancellationToken cancellationToken)
    {
        if (!await db.Users.AnyAsync(u => u.Id == userId, cancellationToken))
        {
            throw ApiException.BadRequest($"Atanan kişi bulunamadı: {userId} numaralı kullanıcı yok.");
        }
    }
}
