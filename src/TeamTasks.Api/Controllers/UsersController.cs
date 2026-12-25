using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TeamTasks.Api.Auth;
using TeamTasks.Api.Contracts;
using TeamTasks.Api.Data;

namespace TeamTasks.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(AppDbContext db, CurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<List<UserResponse>> GetAll(CancellationToken cancellationToken) =>
        await db.Users
            .OrderBy(u => u.Id)
            .Select(u => new UserResponse(u.Id, u.Name, u.Role))
            .ToListAsync(cancellationToken);

    /// <summary>İsteği yapan kullanıcıyı döner.</summary>
    [HttpGet("me")]
    public UserResponse GetMe()
    {
        var user = currentUser.User;
        return new UserResponse(user.Id, user.Name, user.Role);
    }
}
