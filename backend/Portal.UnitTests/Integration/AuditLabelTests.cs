using Microsoft.Extensions.DependencyInjection;
using Portal.Domain.Entities;
using Portal.Domain.Enums;
using Portal.Infrastructure.Persistence;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class AuditLabelTests(ApiFactory factory)
{
    private async Task<Guid> SeedAsync(string entityType, string changes)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var id = Guid.NewGuid();
        db.AuditLogs.Add(new AuditLog { Id = id, At = DateTime.UtcNow, ActorName = "test", Action = AuditAction.Update, EntityType = entityType, Changes = changes });
        await db.SaveChangesAsync();
        return id;
    }

    [Fact]
    public async Task Detail_NamesEntityAndFields_FromLabelsOrHumanizedFallback()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var id = await SeedAsync(
            "AppUser",
            """[{"field":"PreferredLanguage","old":"vi","new":"en"},{"field":"SomethingNewField","old":"a","new":"b"},{"field":"camelCaseKey","old":"a","new":"b"}]""");

        var detail = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/audit-logs/{id}", admin))).GetProperty("data");

        Assert.Equal("Người dùng", detail.GetProperty("entityName").GetString());
        var changes = detail.GetProperty("changes").EnumerateArray().ToList();
        Assert.Equal("Ngôn ngữ", changes[0].GetProperty("fieldName").GetString());
        Assert.Equal("Something new field", changes[1].GetProperty("fieldName").GetString());
        Assert.False(changes[2].TryGetProperty("fieldName", out var missing) && missing.ValueKind != System.Text.Json.JsonValueKind.Null);
    }

    [Fact]
    public async Task List_ReturnsReadableEntityName_AndRawTypeForFiltering()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        await SeedAsync("Department", "[]");

        var rows = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/audit-logs?entityType=Department", admin))).GetProperty("data").EnumerateArray().ToList();

        Assert.NotEmpty(rows);
        Assert.All(rows, r =>
        {
            Assert.Equal("Department", r.GetProperty("entityType").GetString());
            Assert.Equal("Phòng ban", r.GetProperty("entityName").GetString());
        });
    }

    [Fact]
    public async Task List_ResolvesTargetName_AndActorsListsEachActorOnce()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var departmentId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Departments.Add(new Department { Id = departmentId, Name = "Kho vận lưu" });
            db.AuditLogs.Add(new AuditLog { Id = Guid.NewGuid(), At = DateTime.UtcNow, ActorId = actorId, ActorName = "Người thử", Action = AuditAction.Update, EntityType = "Department", EntityId = departmentId.ToString() });
            db.AuditLogs.Add(new AuditLog { Id = Guid.NewGuid(), At = DateTime.UtcNow, ActorId = actorId, ActorName = "Người thử", Action = AuditAction.Update, EntityType = "Department", EntityId = departmentId.ToString() });
            await db.SaveChangesAsync();
        }

        var rows = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/audit-logs?actorId={actorId}", admin))).GetProperty("data").EnumerateArray().ToList();
        var actors = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/audit-logs/actors", admin))).GetProperty("data").EnumerateArray().ToList();

        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal("Kho vận lưu", r.GetProperty("targetName").GetString()));
        Assert.Single(actors, a => a.GetProperty("id").GetGuid() == actorId);
    }
}
