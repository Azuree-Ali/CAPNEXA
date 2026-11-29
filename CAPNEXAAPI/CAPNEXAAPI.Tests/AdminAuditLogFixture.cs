using CAPNEXAAPI.DataAccess;
using CAPNEXAAPI.Models;
using CAPNEXAAPI.Repositories;
using CAPNEXAAPI.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CAPNEXAAPI.Tests;

internal sealed class AdminAuditLogFixture : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly ServiceProvider _provider;

    public ApplicationDbContext Db { get; }
    public AdminAuditLogService AuditLogService { get; }

    private AdminAuditLogFixture(
        SqliteConnection connection,
        ServiceProvider provider,
        ApplicationDbContext db)
    {
        _connection = connection;
        _provider = provider;
        Db = db;
        AuditLogService = new AdminAuditLogService(
            new Repository<AuditLog>(db),
            new Repository<ApplicationUser>(db));
    }

    public static async Task<AdminAuditLogFixture> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        var provider = services.BuildServiceProvider();
        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();
        return new AdminAuditLogFixture(connection, provider, db);
    }

    public async Task<ApplicationUser> CreateUserAsync(
        string email,
        string firstName,
        string lastName)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = firstName,
            LastName = lastName
        };
        Db.Users.Add(user);
        await Db.SaveChangesAsync();
        return user;
    }

    public async Task<AuditLog> CreateLogAsync(
        string? userId,
        string action,
        DateTime createdAt,
        string? entityName = null,
        string? entityId = null,
        string? description = null)
    {
        var log = new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Description = description,
            CreatedAt = createdAt
        };
        Db.AuditLogs.Add(log);
        await Db.SaveChangesAsync();
        return log;
    }

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await _provider.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
