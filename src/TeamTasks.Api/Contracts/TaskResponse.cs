using System.Linq.Expressions;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Contracts;

public record TaskResponse(
    int Id,
    string Title,
    string? Description,
    int AssigneeId,
    string AssigneeName,
    TaskPriority Priority,
    DateOnly DueDate,
    TaskItemStatus Status)
{
    /// <summary>Sorguda kullanılır; yalnızca cevapta gereken sütunlar okunur.</summary>
    public static readonly Expression<Func<TaskItem, TaskResponse>> FromTask = task => new TaskResponse(
        task.Id,
        task.Title,
        task.Description,
        task.AssigneeId,
        task.Assignee.Name,
        task.Priority,
        task.DueDate,
        task.Status);
}
