using System.ComponentModel.DataAnnotations;

namespace TeamTasks.Api.Contracts;

public class UpdateSubtaskRequest
{
    [Required(ErrorMessage = "Başlık zorunludur.")]
    [MaxLength(200, ErrorMessage = "Başlık en fazla 200 karakter olabilir.")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Tamamlanma bilgisi zorunludur.")]
    public bool? IsCompleted { get; set; }
}
