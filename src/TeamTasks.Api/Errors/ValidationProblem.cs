using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace TeamTasks.Api.Errors;

/// <summary>Doğrulama hatalarını diğer hatalarla aynı biçimde ve Türkçe döner.</summary>
public static class ValidationProblem
{
    public static IActionResult Create(ActionContext context)
    {
        var errors = new ModelStateDictionary();
        foreach (var (key, entry) in context.ModelState)
        {
            foreach (var error in entry.Errors)
            {
                errors.AddModelError(key, MessageFor(key, error.ErrorMessage));
            }
        }

        var problem = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>()
            .CreateValidationProblemDetails(
                context.HttpContext,
                errors,
                StatusCodes.Status400BadRequest,
                title: "Geçersiz istek",
                detail: "Gönderilen bilgiler geçersiz. Ayrıntılar errors alanında.");

        return new BadRequestObjectResult(problem);
    }

    // "$" ile başlayan anahtarlar JSON'ın okunamayan yerini gösterir. Kütüphanenin mesajı
    // kodun içindeki tür adlarını taşıdığı için dışarı verilmez.
    private static string MessageFor(string key, string message) =>
        key.StartsWith('$') ? "Değer okunamadı; türünü ve biçimini kontrol edin." : message;
}
