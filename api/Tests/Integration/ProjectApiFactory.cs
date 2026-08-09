using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using ProjectTracker.Api.Data;

namespace ProjectTracker.Api.Tests.Integration;

/// <summary>
/// Boots the real application — real routing, real model binding, real filters —
/// against a private in-memory SQLite database.
/// </summary>
/// <remarks>
/// The point of these tests is the HTTP contract itself (status codes, the error
/// envelope, the Location header), which unit tests on the service cannot cover
/// because none of that code runs there.
/// </remarks>
public sealed class ProjectApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public ProjectApiFactory() => _connection.Open();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // Program refuses to start without one; the DbContext registration below
        // replaces it, so the value only has to be present.
        builder.UseSetting("ConnectionStrings:Default", "Data Source=:memory:");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<AppDbContext>();
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // The app only migrates automatically in Development.
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
