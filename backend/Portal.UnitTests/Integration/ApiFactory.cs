using System.Collections.Concurrent;
using BuildingBlocks.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Domain.Enums;
using Portal.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Portal.UnitTests.Integration;

/// <summary>Email sender that records messages instead of sending them, so tests can assert that jobs ran.</summary>
public class CapturingEmailSender : IEmailSender
{
    public ConcurrentQueue<EmailMessage> Sent { get; } = new();

    public Task<BaseResponse> SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        Sent.Enqueue(message);
        var response = new BaseResponse();
        response.Ok();
        return Task.FromResult(response);
    }
}

/// <summary>Runs the real API on a real PostgreSQL (Testcontainers); Redis is replaced by an in-memory cache so tests do not depend on it.</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Admin12345!x";
    public const string UserPassword = "Sample12345!x";
    private readonly PostgreSqlContainer _pg = new PostgreSqlBuilder("postgres:17").Build();

    public CapturingEmailSender Email { get; } = new();

    public virtual async Task InitializeAsync()
    {
        await _pg.StartAsync();
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", _pg.GetConnectionString());
        Environment.SetEnvironmentVariable("Jwt__Key", "integration-test-signing-key-0123456789abcdef");
        Environment.SetEnvironmentVariable("Encryption__Key", "integration-test-encryption-key-0123456789");
        Environment.SetEnvironmentVariable("Seed__AdminEmail", AdminEmail);
        Environment.SetEnvironmentVariable("Seed__AdminPassword", AdminPassword);
        Environment.SetEnvironmentVariable("Swagger__Enabled", "false");
        Environment.SetEnvironmentVariable("RateLimiting__LoginPerMinute", "1000");
        Environment.SetEnvironmentVariable("RateLimiting__RefreshPerMinute", "1000");
        Environment.SetEnvironmentVariable("RateLimiting__PublicPerMinute", "1000");
        Environment.SetEnvironmentVariable("RateLimiting__PublicPerLinkPerMinute", "1000");
        // One server, so no backplane: tests do not depend on Redis.
        Environment.SetEnvironmentVariable("Realtime__RedisBackplane", "false");
        Environment.SetEnvironmentVariable("Storage__Local__Path", Path.Combine(Path.GetTempPath(), "portal-test-files"));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(s =>
        {
            s.RemoveAll<IDistributedCache>();
            s.AddSingleton<IDistributedCache>(new MemoryDistributedCache(Microsoft.Extensions.Options.Options.Create(new MemoryDistributedCacheOptions())));
            s.RemoveAll<IEmailSender>();
            s.AddSingleton<IEmailSender>(Email);
        });
    }

    /// <summary>Creates an active user straight in the database (bypassing the invitation flow) and assigns the given roles.</summary>
    public async Task<AppUser> CreateUserAsync(string email, IEnumerable<Guid>? roleIds = null, string fullName = "Test User")
    {
        using var scope = Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = new AppUser { Id = Guid.NewGuid(), UserName = email, Email = email, EmailConfirmed = true, FullName = fullName, Status = UserStatus.Active };
        var created = await users.CreateAsync(user, UserPassword);
        Assert.True(created.Succeeded, string.Join(";", created.Errors.Select(e => e.Code)));
        foreach (var roleId in roleIds ?? [])
        {
            db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = roleId });
        }
        await db.SaveChangesAsync();
        return user;
    }

    /// <summary>Locks every administrator except the given one, so a test can exercise the "last active admin" rule.</summary>
    public async Task LockOtherAdminsAsync(Guid keep)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var adminRole = await db.Roles.Where(r => r.IsSystem && r.Name == "Quản trị viên").Select(r => r.Id).FirstAsync();
        var others = await (from ur in db.UserRoles join u in db.Users on ur.UserId equals u.Id where ur.RoleId == adminRole && u.Id != keep select u).ToListAsync();
        foreach (var u in others)
        {
            u.Status = UserStatus.Locked;
        }
        await db.SaveChangesAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await _pg.DisposeAsync();
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFactory>;
