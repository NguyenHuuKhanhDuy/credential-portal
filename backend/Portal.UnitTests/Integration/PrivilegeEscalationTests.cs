using System.Net;
using Xunit;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class PrivilegeEscalationTests(ApiFactory factory)
{
    private const string Refused = "PRIVILEGE_ESCALATION";

    private static string Unique(string prefix)
    {
        return $"{prefix}-{Guid.NewGuid():N}"[..20];
    }

    private async Task<(TestApi Api, string Admin, Guid AdminRole, Guid AdminId)> AdminAsync()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var role = Guid.Parse(await api.AdminRoleIdAsync(admin));
        var me = await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me", admin));
        return (api, admin, role, Guid.Parse(me.GetProperty("data").GetProperty("id").GetString()!));
    }

    /// <summary>A signed-in person who is not an administrator and holds only the listed permissions.</summary>
    private async Task<(Guid Id, string Token, Guid Role)> ActorAsync(TestApi api, string admin, params (string Code, string? Scope)[] permissions)
    {
        var role = await api.CreateRoleAsync(admin, Unique("actor"), permissions);
        var user = await factory.CreateUserAsync($"{Unique("actor")}@test.local", [role]);
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        return (user.Id, token, role);
    }

    private static async Task AssertRefusedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(Refused, (await TestApi.Json(response)).GetProperty("errorMessageCode").GetString());
    }

    [Fact]
    public async Task Bulk_AssigningAdministratorToYourself_IsRefused()
    {
        var (api, admin, adminRole, _) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("users.assign_role", null), ("users.view", "company"));

        var response = await api.SendAsync(HttpMethod.Post, "/api/users/bulk", actor.Token, new { action = "assign_role", roleId = adminRole, userIds = new[] { actor.Id } });

        await AssertRefusedAsync(response);
    }

    [Fact]
    public async Task Bulk_AssigningAnyRoleToYourself_FailsThatRow()
    {
        var (api, admin, _, _) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("users.assign_role", null), ("users.view", "company"));
        var small = await api.CreateRoleAsync(admin, Unique("small"), ("users.view", "company"));

        var response = await api.SendAsync(HttpMethod.Post, "/api/users/bulk", actor.Token, new { action = "assign_role", roleId = small, userIds = new[] { actor.Id } });

        var row = (await TestApi.Json(response)).GetProperty("data").GetProperty("rows")[0];
        Assert.False(row.GetProperty("success").GetBoolean());
        Assert.Equal("ROLE_SELF_CHANGE", row.GetProperty("errorMessageCode").GetString());
    }

    [Fact]
    public async Task AssigningOrInvitingWithMoreThanYouHold_IsRefused()
    {
        var (api, admin, adminRole, _) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("users.assign_role", null), ("users.invite", null), ("users.view", "company"));
        var stronger = await api.CreateRoleAsync(admin, Unique("stronger"), ("roles.manage", null));
        var victim = await factory.CreateUserAsync($"{Unique("plain")}@test.local");

        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Put, $"/api/users/{victim.Id}/roles", actor.Token, new { roleIds = new[] { stronger } }));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Put, $"/api/users/{victim.Id}/roles", actor.Token, new { roleIds = new[] { adminRole } }));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Post, "/api/users/invite", actor.Token, new { email = $"{Unique("inv")}@test.local", fullName = "Invited", roleIds = new[] { adminRole } }));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Post, "/api/users/invite-batch", actor.Token, new { emails = new[] { $"{Unique("inv")}@test.local" }, roleId = stronger }));
    }

    [Fact]
    public async Task RoleManager_CannotGiveARoleMoreThanTheyHold()
    {
        var (api, admin, _, _) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("roles.view", null), ("roles.manage", null));
        var more = new[] { new { code = "roles.view", scope = (string?)null }, new { code = "roles.manage", scope = (string?)null }, new { code = "settings.manage", scope = (string?)null } };
        var stronger = await api.CreateRoleAsync(admin, Unique("stronger"), ("settings.manage", null));

        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Put, $"/api/roles/{actor.Role}", actor.Token, new { name = Unique("mine"), permissions = more }));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Post, "/api/roles", actor.Token, new { name = Unique("new"), permissions = more }));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Post, $"/api/roles/{stronger}/duplicate", actor.Token));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Post, $"/api/roles/{stronger}/default", actor.Token));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Delete, $"/api/roles/{stronger}", actor.Token));
    }

    [Fact]
    public async Task TakingOverAnAdministratorAccount_IsRefused()
    {
        var (api, admin, adminRole, _) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("users.edit", "company"), ("users.view", "company"), ("users.lock", null), ("users.reset_credentials", null), ("users.assign_role", null));
        var other = await factory.CreateUserAsync($"{Unique("adm")}@test.local", [adminRole]);

        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Put, $"/api/users/{other.Id}", actor.Token, new { fullName = "Test User", email = $"{Unique("evil")}@test.local" }));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Post, $"/api/users/{other.Id}/reset-credentials", actor.Token, new { resetPassword = true, resetTwoFactor = true }));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Post, "/api/users/lock", actor.Token, new { userIds = new[] { other.Id }, locked = true, reason = "Test" }));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Delete, $"/api/users/{other.Id}/sessions", actor.Token));
        await AssertRefusedAsync(await api.SendAsync(HttpMethod.Put, $"/api/users/{other.Id}/roles", actor.Token, new { roleIds = Array.Empty<Guid>() }));
    }

    [Fact]
    public async Task LimitedViewer_CannotActOnPeopleTheyCannotSee()
    {
        var (api, admin, _, _) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("users.view", "own"), ("users.lock", null), ("users.edit", "company"));
        var stranger = await factory.CreateUserAsync($"{Unique("far")}@test.local");

        var response = await api.SendAsync(HttpMethod.Post, "/api/users/lock", actor.Token, new { userIds = new[] { stranger.Id }, locked = true, reason = "Test" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task LimitedViewer_CannotMoveThemselvesIntoAnotherDepartment()
    {
        var (api, admin, _, _) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("users.view", "own"), ("users.edit", "company"));
        var created = await api.SendAsync(HttpMethod.Post, "/api/departments", admin, new { name = Unique("dept"), code = Unique("D")[..10] });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var departmentId = (await TestApi.Json(created)).GetProperty("data").GetProperty("id").GetString();

        var response = await api.SendAsync(HttpMethod.Put, $"/api/users/{actor.Id}", actor.Token, new { fullName = "Test User", departmentId });

        await AssertRefusedAsync(response);
    }

    [Fact]
    public async Task ActingWithinYourOwnAccess_StillWorks()
    {
        var (api, admin, _, _) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("users.assign_role", null), ("users.view", "company"));
        var small = await api.CreateRoleAsync(admin, Unique("small"), ("users.view", "company"));
        var victim = await factory.CreateUserAsync($"{Unique("plain")}@test.local");

        var response = await api.SendAsync(HttpMethod.Put, $"/api/users/{victim.Id}/roles", actor.Token, new { roleIds = new[] { small } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
    [Fact]
    public async Task Grants_ListOnlyWhatTheCallerHolds_AndUsersCarryCanManage()
    {
        var (api, admin, adminRole, adminId) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("users.view", "company"), ("users.invite", null), ("roles.view", null));

        var grants = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me/grants", actor.Token))).GetProperty("data");
        var assignable = grants.GetProperty("assignableRoleIds").EnumerateArray().Select(x => x.GetGuid()).ToList();
        var target = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/users/{adminId}/detail", actor.Token))).GetProperty("data");
        var self = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/users/{actor.Id}/detail", actor.Token))).GetProperty("data");

        Assert.False(grants.GetProperty("isAdministrator").GetBoolean());
        Assert.Contains(actor.Role, assignable);
        Assert.DoesNotContain(adminRole, assignable);
        Assert.False(target.GetProperty("canManage").GetBoolean());
        Assert.True(self.GetProperty("canManage").GetBoolean());
    }

    [Fact]
    public async Task BulkLock_SkipsPeopleBeyondTheCaller_AndLocksTheRest()
    {
        var (api, admin, adminRole, _) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("users.view", "company"), ("users.lock", null));
        var higher = await factory.CreateUserAsync($"{Unique("adm")}@test.local", [adminRole]);
        var plain = await factory.CreateUserAsync($"{Unique("plain")}@test.local");

        var response = await api.SendAsync(HttpMethod.Post, "/api/users/lock", actor.Token, new { userIds = new[] { higher.Id, plain.Id }, locked = true, reason = "Test" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await TestApi.Json(response)).GetProperty("data");
        Assert.Equal(1, data.GetProperty("changed").GetInt32());
        var skipped = Assert.Single(data.GetProperty("skipped").EnumerateArray().ToList());
        Assert.Equal(higher.Id, skipped.GetProperty("id").GetGuid());
        Assert.Equal("beyond", skipped.GetProperty("reason").GetString());
    }

    [Fact]
    public async Task ImportPreview_MarksRolesBeyondTheCallerAsErrors()
    {
        var (api, admin, _, _) = await AdminAsync();
        var actor = await ActorAsync(api, admin, ("users.view", "company"), ("users.invite", null));
        var stronger = Unique("stronger");
        await api.CreateRoleAsync(admin, stronger, ("settings.manage", null));
        var csv = $"email,ho_ten,vai_tro\n{Unique("imp")}@test.local,Person One,{stronger}\n";

        var response = await api.SendAsync(HttpMethod.Post, "/api/users/import/preview", actor.Token, new { content = csv });

        var row = (await TestApi.Json(response)).GetProperty("data").GetProperty("rows")[0];
        Assert.Equal("invalid", row.GetProperty("status").GetString());
        Assert.Equal("role_beyond", row.GetProperty("errors")[0].GetProperty("code").GetString());
    }
}
