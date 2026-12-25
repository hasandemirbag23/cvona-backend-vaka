using System.ComponentModel.DataAnnotations;
using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Contracts;

public class ChangeStatusRequest
{
    [Required(ErrorMessage = "Yeni durum zorunludur.")]
    public TaskItemStatus? Status { get; set; }
}
