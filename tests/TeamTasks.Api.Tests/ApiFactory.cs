using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace TeamTasks.Api.Tests;

/// <summary>API'yi geçici ve boş bir SQLite dosyasıyla çalıştırır.</summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"teamtasks-test-{Guid.NewGuid()}.db");

    private string ConnectionString => $"Data Source={_databasePath}";

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        using (var connection = new SqliteConnection(ConnectionString))
        {
            SqliteConnection.ClearPool(connection);
        }

        File.Delete(_databasePath);
    }
}
