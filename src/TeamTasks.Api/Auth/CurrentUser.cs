using TeamTasks.Api.Entities;

namespace TeamTasks.Api.Auth;

/// <summary>İsteği yapan kullanıcı. Her istekte CurrentUserMiddleware tarafından doldurulur.</summary>
public class CurrentUser
{
    private User? _user;

    public User User
    {
        get => _user ?? throw new InvalidOperationException("İsteği yapan kullanıcı belirlenmedi.");
        set => _user = value;
    }
}
