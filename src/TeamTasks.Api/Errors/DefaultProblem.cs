using Microsoft.AspNetCore.Mvc;

namespace TeamTasks.Api.Errors;

/// <summary>ASP.NET Core'un kendi ürettiği, nedeni yazmayan hata cevaplarına Türkçe açıklama ekler.</summary>
public static class DefaultProblem
{
    public static void Describe(ProblemDetails problem)
    {
        if (problem.Detail is not null)
        {
            return;
        }

        (problem.Title, problem.Detail) = problem.Status switch
        {
            StatusCodes.Status404NotFound => ("Adres bulunamadı", "Bu adreste bir kaynak yok."),
            StatusCodes.Status405MethodNotAllowed => ("Yöntem desteklenmiyor", "Bu adres kullanılan HTTP yöntemini desteklemiyor."),
            StatusCodes.Status415UnsupportedMediaType => ("Biçim desteklenmiyor", "İstek gövdesi application/json olarak gönderilmeli."),
            StatusCodes.Status500InternalServerError => ("Sunucu hatası", "Beklenmeyen bir hata oluştu."),
            _ => (problem.Title, "İstek işlenemedi.")
        };
    }
}
