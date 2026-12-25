using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Data;

namespace TeamTasks.Api.Auth;

/// <summary>X-User-Id başlığındaki kullanıcıyı bulur; bulamazsa isteği 401 ile reddeder.</summary>
public class CurrentUserMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-User-Id";

    public async Task InvokeAsync(HttpContext context, AppDbContext db, CurrentUser currentUser)
    {
        var header = context.Request.Headers[HeaderName].ToString();

        if (string.IsNullOrWhiteSpace(header))
        {
            await RejectAsync(context, $"İsteği yapan kullanıcı belirtilmemiş. {HeaderName} başlığını ekleyin.");
            return;
        }

        if (!int.TryParse(header, NumberStyles.None, CultureInfo.InvariantCulture, out var userId))
        {
            await RejectAsync(context, $"{HeaderName} başlığı bir kullanıcı numarası olmalı.");
            return;
        }

        var user = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, context.RequestAborted);

        if (user is null)
        {
            await RejectAsync(context, $"{userId} numaralı kullanıcı bulunamadı.");
            return;
        }

        currentUser.User = user;
        await next(context);
    }

    private static Task RejectAsync(HttpContext context, string detail) =>
        Results.Problem(detail, statusCode: StatusCodes.Status401Unauthorized, title: "Kullanıcı doğrulanamadı")
            .ExecuteAsync(context);
}
