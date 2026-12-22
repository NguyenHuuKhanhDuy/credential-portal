using System.Net;
using System.Text.Json;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class RoleLifecycleTests(ApiFactory factory)
{
    private const string AdminPermission = "users.view";
    private const string StaffPermission = "credential_templates.manage";

    private TestApi Api()
    {
        return TestApi.Create(factory);
    }

    private static string Unique(string prefix)
    {
        return $"{prefix}-{Guid.NewGuid():N}"[..20];
    }

    private static string? ScopeFor(string code)
    {
        if (code == AdminPermission)
        {
            return "company";
        }

        return null;
    }

    private static async Task<Guid> CreateAsync(TestApi api, string admin, string name, string audience, params string[] permissions)
    {
        var body = new
        {
            name,
            audience,
            permissions = permissions.Select(code => new { code, scope = ScopeFor(code) }).ToArray(),
        };
        var response = await api.SendAsync(HttpMethod.Post, "/api/roles", admin, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await TestApi.Json(response);
        return Guid.Parse(json.GetProperty("data").GetProperty("id").GetString()!);
    }

    private static async Task<JsonElement> GetAsync(TestApi api, string admin, Guid id)
    {
        var json = await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/roles/{id}", admin));
        return json.GetProperty("data");
    }

    private static async Task<Guid> DefaultRoleIdAsync(TestApi api, string admin)
    {
        var json = await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/roles", admin));
        var role = json.GetProperty("data").EnumerateArray().Single(r => r.GetProperty("isDefault").GetBoolean());
        return Guid.Parse(role.GetProperty("id").GetString()!);
    }

    private static async Task<string> ErrorCodeAsync(HttpResponseMessage response)
    {
        var json = await TestApi.Json(response);
        return json.GetProperty("errorMessageCode").GetString()!;
    }

    [Fact]
    public async Task Create_StaffOnly_DropsAdministrationPermissions()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();

        var id = await CreateAsync(api, admin, Unique("staff"), "staff", AdminPermission, StaffPermission);

        var role = await GetAsync(api, admin, id);
        Assert.Equal("staff", role.GetProperty("audience").GetString());
        var codes = role.GetProperty("permissions").EnumerateArray().Select(p => p.GetProperty("code").GetString()).ToList();
        Assert.Contains(StaffPermission, codes);
        Assert.DoesNotContain(AdminPermission, codes);
    }

    [Fact]
    public async Task Update_ToStaffOnly_StripsAdministrationPermissions()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var id = await CreateAsync(api, admin, Unique("both"), "both", AdminPermission, StaffPermission);

        var body = new
        {
            name = Unique("renamed"),
            description = "x",
            audience = "staff",
            permissions = new[] { new { code = AdminPermission, scope = ScopeFor(AdminPermission) }, new { code = StaffPermission, scope = ScopeFor(StaffPermission) } },
        };
        var response = await api.SendAsync(HttpMethod.Put, $"/api/roles/{id}", admin, body);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var role = await GetAsync(api, admin, id);
        Assert.Equal("staff", role.GetProperty("audience").GetString());
        var codes = role.GetProperty("permissions").EnumerateArray().Select(p => p.GetProperty("code").GetString()).ToList();
        Assert.DoesNotContain(AdminPermission, codes);
    }

    [Fact]
    public async Task UpdatedInfo_IsReturnedInListAndDetail_ForCustomRolesOnly()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var id = await CreateAsync(api, admin, Unique("meta"), "both");

        var role = await GetAsync(api, admin, id);
        Assert.NotEqual(JsonValueKind.Null, role.GetProperty("updatedAt").ValueKind);
        Assert.False(string.IsNullOrWhiteSpace(role.GetProperty("updatedByName").GetString()));

        var list = await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/roles", admin));
        var items = list.GetProperty("data").EnumerateArray().ToList();
        var custom = items.Single(r => r.GetProperty("id").GetString() == id.ToString());
        Assert.NotEqual(JsonValueKind.Null, custom.GetProperty("updatedAt").ValueKind);
        var system = items.First(r => r.GetProperty("isSystem").GetBoolean() && r.GetProperty("audience").GetString() == "both");
        Assert.False(system.TryGetProperty("updatedAt", out var systemUpdated) && systemUpdated.ValueKind != JsonValueKind.Null);
    }

    [Fact]
    public async Task SetDefault_KeepsExactlyOneDefault_AndRejectsRoleRequiringTwoFactor()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var original = await DefaultRoleIdAsync(api, admin);
        var candidate = await CreateAsync(api, admin, Unique("default"), "both");

        try
        {
            var set = await api.SendAsync(HttpMethod.Post, $"/api/roles/{candidate}/default", admin);
            Assert.Equal(HttpStatusCode.OK, set.StatusCode);
            Assert.Equal(candidate, await DefaultRoleIdAsync(api, admin));

            var adminRole = Guid.Parse(await api.AdminRoleIdAsync(admin));
            var rejected = await api.SendAsync(HttpMethod.Post, $"/api/roles/{adminRole}/default", admin);
            Assert.NotEqual(HttpStatusCode.OK, rejected.StatusCode);
            Assert.Equal("ROLE_DEFAULT_INVALID", await ErrorCodeAsync(rejected));
            Assert.Equal(candidate, await DefaultRoleIdAsync(api, admin));
        }
        finally
        {
            await api.SendAsync(HttpMethod.Post, $"/api/roles/{original}/default", admin);
        }
    }

    [Fact]
    public async Task Delete_DefaultRole_IsBlocked()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var defaultRole = await DefaultRoleIdAsync(api, admin);

        var response = await api.SendAsync(HttpMethod.Delete, $"/api/roles/{defaultRole}", admin);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("ROLE_IS_DEFAULT", await ErrorCodeAsync(response));
    }

    [Fact]
    public async Task Delete_RoleWithMembers_RequiresReplacement_AndMovesMembers()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var doomed = await CreateAsync(api, admin, Unique("doomed"), "both");
        var replacement = await CreateAsync(api, admin, Unique("target"), "both");
        var user = await factory.CreateUserAsync($"{Unique("member")}@test.local", [doomed]);

        var missing = await api.SendAsync(HttpMethod.Delete, $"/api/roles/{doomed}", admin);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal("ROLE_REPLACEMENT_REQUIRED", await ErrorCodeAsync(missing));

        var self = await api.SendAsync(HttpMethod.Delete, $"/api/roles/{doomed}?replacementRoleId={doomed}", admin);
        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);

        var deleted = await api.SendAsync(HttpMethod.Delete, $"/api/roles/{doomed}?replacementRoleId={replacement}", admin);
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);

        var gone = await api.SendAsync(HttpMethod.Get, $"/api/roles/{doomed}", admin);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        var moved = await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/users/{user.Id}", admin));
        var roleIds = moved.GetProperty("data").GetProperty("roles").EnumerateArray().Select(r => r.GetProperty("id").GetString()).ToList();
        Assert.Equal([replacement.ToString()], roleIds);
    }

    [Fact]
    public async Task Delete_RoleWithoutMembers_NeedsNoReplacement()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var id = await CreateAsync(api, admin, Unique("empty"), "both");

        var deleted = await api.SendAsync(HttpMethod.Delete, $"/api/roles/{id}", admin);

        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
    }

    [Fact]
    public async Task Invite_WithoutRoles_GetsTheDefaultRole()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var defaultRole = await DefaultRoleIdAsync(api, admin);
        var email = $"{Unique("invitee")}@test.local";

        var invite = await api.SendAsync(HttpMethod.Post, "/api/users/invite", admin, new { email, fullName = "Default Role", roleIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.OK, invite.StatusCode);
        var id = (await TestApi.Json(invite)).GetProperty("data").GetProperty("userId").GetString();

        var user = await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/users/{id}", admin));
        var roleIds = user.GetProperty("data").GetProperty("roles").EnumerateArray().Select(r => r.GetProperty("id").GetString()).ToList();
        Assert.Equal([defaultRole.ToString()], roleIds);
    }
}
