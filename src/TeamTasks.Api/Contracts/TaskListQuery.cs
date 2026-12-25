using System.ComponentModel.DataAnnotations;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Contracts;

public class TaskListQuery
{
    public TaskItemStatus? Status { get; set; }

    public int? AssigneeId { get; set; }

    /// <summary>true ise yalnızca son tarihi geçmiş ve tamamlanmamış görevler gelir.</summary>
    public bool Overdue { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "Sayfa numarası 1 ile 1.000.000 arasında olmalıdır.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "Sayfa boyutu 1 ile 100 arasında olmalıdır.")]
    public int PageSize { get; set; } = 20;
}
