namespace TeamTasks.Api.Errors;

/// <summary>İsteğin neden reddedildiğini, dönülecek HTTP durum koduyla birlikte taşır.</summary>
public class ApiException(int statusCode, string title, string detail) : Exception(detail)
{
    public int StatusCode { get; } = statusCode;
    public string Title { get; } = title;

    public static ApiException NotFound(string detail) =>
        new(StatusCodes.Status404NotFound, "Kayıt bulunamadı", detail);

    public static ApiException TaskNotFound(int id) => NotFound($"{id} numaralı görev bulunamadı.");

    public static ApiException Forbidden(string detail) =>
        new(StatusCodes.Status403Forbidden, "Yetkiniz yok", detail);

    public static ApiException BadRequest(string detail) =>
        new(StatusCodes.Status400BadRequest, "Geçersiz istek", detail);

    public static ApiException Conflict(string detail) =>
        new(StatusCodes.Status409Conflict, "İşlem yapılamadı", detail);
}
