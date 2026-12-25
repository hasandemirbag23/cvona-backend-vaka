namespace TeamTasks.Api.Entities;

/// <summary>Bir görevin durum geçmişindeki tek kayıt: kim, ne zaman, hangi durumdan hangi duruma.</summary>
public class StatusChange
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public TaskItemStatus FromStatus { get; set; }
    public TaskItemStatus ToStatus { get; set; }
    public DateTime ChangedAt { get; set; }

    public int ChangedById { get; set; }
    public User ChangedBy { get; set; } = null!;
}
