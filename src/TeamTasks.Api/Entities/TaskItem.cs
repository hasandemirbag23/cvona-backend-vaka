namespace TeamTasks.Api.Entities;

// System.Threading.Tasks.Task ile karışmaması için adı TaskItem.
public class TaskItem
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public TaskPriority Priority { get; set; }
    public DateOnly DueDate { get; set; }
    public TaskItemStatus Status { get; set; } = TaskItemStatus.ToDo;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public int AssigneeId { get; set; }
    public User Assignee { get; set; } = null!;

    public List<Subtask> Subtasks { get; } = [];
}
