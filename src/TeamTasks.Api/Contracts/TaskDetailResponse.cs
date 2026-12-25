using System.Linq.Expressions;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Contracts;

/// <summary>Tek bir görevin alt görevleriyle birlikte cevabı. Liste cevabında alt görevler yer almaz.</summary>
public record TaskDetailResponse(
    int Id,
    string Title,
    string? Description,
    int AssigneeId,
    string AssigneeName,
    TaskPriority Priority,
    DateOnly DueDate,
    TaskItemStatus Status,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    List<SubtaskResponse> Subtasks)
{
    public static readonly Expression<Func<TaskItem, TaskDetailResponse>> FromTask = task => new TaskDetailResponse(
        task.Id,
        task.Title,
        task.Description,
        task.AssigneeId,
        task.Assignee.Name,
        task.Priority,
        task.DueDate,
        task.Status,
        task.StartedAt,
        task.CompletedAt,
        task.Subtasks
            .OrderBy(s => s.Id)
            .Select(s => new SubtaskResponse(s.Id, s.Title, s.IsCompleted))
            .ToList());
}
