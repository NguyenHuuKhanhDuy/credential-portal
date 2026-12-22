using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Portal.Domain.Entities;
using Portal.Infrastructure.Persistence;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class AdminFlowTests(ApiFactory factory)
{
    private TestApi Api() => TestApi.Create(factory);

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..20];

    [Fact]
    public async Task Invite_EnqueuesJob_ThatCallsEmailSender_AndAcceptActivatesUser()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var email = $"{Unique("lan")}@test.local";

        var invite = await api.SendAsync(HttpMethod.Post, "/api/users/invite", admin, new { email, fullName = "Lan Vo", roleIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.OK, invite.StatusCode);

        // The Hangfire server runs inside the API, so the fake sender receives the message shortly after.
        Rcpt? message = null;
        for (var i = 0; i < 40 && message is null; i++)
        {
            message = factory.Email.Sent.Where(m => m.To == email).Select(m => new Rcpt(m.Data["link"])).FirstOrDefault();
            if (message is null)
            {
                await Task.Delay(500);
            }
        }
        Assert.NotNull(message);
        Assert.DoesNotContain("password", message!.Link, StringComparison.OrdinalIgnoreCase);

        var token = Uri.UnescapeDataString(message.Link.Split("token=")[1]);
        var accept = await api.SendAsync(HttpMethod.Post, "/auth/accept-invite", null, new { token, password = ApiFactory.UserPassword });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
        var (access, _) = await api.LoginAsync(email, ApiFactory.UserPassword);
        Assert.False(string.IsNullOrEmpty(access));

        // An accepted invitation cannot be reused.
        var again = await api.SendAsync(HttpMethod.Post, "/auth/accept-invite", null, new { token, password = ApiFactory.UserPassword });
        Assert.NotEqual(HttpStatusCode.OK, again.StatusCode);
    }

    private record Rcpt(string Link);

    [Fact]
    public async Task Invite_DuplicateEmail_Returns409()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var res = await api.SendAsync(HttpMethod.Post, "/api/users/invite", admin, new { email = ApiFactory.AdminEmail, fullName = "Dup", roleIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("USER_EMAIL_EXISTS", (await TestApi.Json(res)).GetProperty("errorMessageCode").GetString());
    }

    [Fact]
    public async Task Lock_RevokesAllSessions_AndBlocksLogin_UnlockRestores()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var user = await factory.CreateUserAsync($"{Unique("lock")}@test.local");
        var (_, cookie1) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var (_, cookie2) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);

        var locked = await api.SendAsync(HttpMethod.Post, "/api/users/lock", admin, new { userIds = new[] { user.Id }, locked = true, reason = "Test" });
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.SendAsync(HttpMethod.Post, "/auth/refresh", null, null, cookie1)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.SendAsync(HttpMethod.Post, "/auth/refresh", null, null, cookie2)).StatusCode);
        var login = await api.Client.PostAsJsonAsyncCompat("/auth/login", new { email = user.Email, password = ApiFactory.UserPassword, remember = false });
        Assert.Equal(HttpStatusCode.Locked, login.StatusCode);

        await api.SendAsync(HttpMethod.Post, "/api/users/lock", admin, new { userIds = new[] { user.Id }, locked = false });
        var (access, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        Assert.False(string.IsNullOrEmpty(access));
    }

    [Fact]
    public async Task Lock_Self_Returns400_CannotLockSelf()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var me = await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me", admin));
        var myId = me.GetProperty("data").GetProperty("id").GetString();
        var res = await api.SendAsync(HttpMethod.Post, "/api/users/lock", admin, new { userIds = new[] { myId }, locked = true, reason = "Test" });
        Assert.Equal("CANNOT_LOCK_SELF", (await TestApi.Json(res)).GetProperty("errorMessageCode").GetString());
    }

    [Fact]
    public async Task ChangeRoles_AssignsRole_AndNonAdministratorCannotDemoteOne()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var adminRole = await api.AdminRoleIdAsync(admin);
        var viewer = await api.CreateRoleAsync(admin, Unique("viewer"), ("users.view", "company"));
        var user = await factory.CreateUserAsync($"{Unique("role")}@test.local");

        var assign = await api.SendAsync(HttpMethod.Put, $"/api/users/{user.Id}/roles", admin, new { roleIds = new[] { viewer } });
        Assert.Equal(HttpStatusCode.OK, assign.StatusCode);
        var list = await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/users/{user.Id}", admin));
        Assert.Equal(viewer.ToString(), list.GetProperty("data").GetProperty("roles")[0].GetProperty("id").GetString());

        // Nobody changes their own role.
        var me = await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me", admin));
        var myId = me.GetProperty("data").GetProperty("id").GetString();
        var self = await api.SendAsync(HttpMethod.Put, $"/api/users/{myId}/roles", admin, new { roleIds = new[] { viewer } });
        Assert.Equal(HttpStatusCode.Forbidden, self.StatusCode);
        Assert.Equal("ROLE_SELF_CHANGE", (await TestApi.Json(self)).GetProperty("errorMessageCode").GetString());

        // Someone who is not an administrator cannot demote one, even the last one.
        var assigner = await api.CreateRoleAsync(admin, Unique("assigner"), ("users.assign_role", null), ("users.view", "company"));
        var manager = await factory.CreateUserAsync($"{Unique("mgr")}@test.local", [assigner]);
        var (managerToken, _) = await api.LoginAsync(manager.Email!, ApiFactory.UserPassword);
        await factory.LockOtherAdminsAsync(Guid.Parse(myId!));
        var demote = await api.SendAsync(HttpMethod.Put, $"/api/users/{myId}/roles", managerToken, new { roleIds = new[] { viewer } });
        Assert.Equal(HttpStatusCode.Forbidden, demote.StatusCode);
        Assert.Equal("PRIVILEGE_ESCALATION", (await TestApi.Json(demote)).GetProperty("errorMessageCode").GetString());
        _ = adminRole;
    }

    [Fact]
    public async Task Bulk_Lock_IsPartial_WhenTargetIsLastAdmin()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var adminRole = Guid.Parse(await api.AdminRoleIdAsync(admin));
        var second = await factory.CreateUserAsync($"{Unique("adm2")}@test.local", [adminRole]);
        var plain = await factory.CreateUserAsync($"{Unique("plain")}@test.local");

        // Lock the second administrator and a plain user: both succeed because the seeded admin stays active.
        var okRes = await api.SendAsync(HttpMethod.Post, "/api/users/bulk", admin, new { action = "lock", reason = "Test", userIds = new[] { second.Id, plain.Id } });
        var ok = (await TestApi.Json(okRes)).GetProperty("data");
        Assert.Equal(2, ok.GetProperty("succeeded").GetInt32());

        // Now the seeded admin (the caller) plus a plain user: the caller row fails, the other succeeds.
        var me = await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me", admin));
        var myId = Guid.Parse(me.GetProperty("data").GetProperty("id").GetString()!);
        var plain2 = await factory.CreateUserAsync($"{Unique("plain")}@test.local");
        var mixed = (await TestApi.Json(await api.SendAsync(HttpMethod.Post, "/api/users/bulk", admin, new { action = "lock", reason = "Test", userIds = new[] { myId, plain2.Id } }))).GetProperty("data");
        Assert.Equal(1, mixed.GetProperty("succeeded").GetInt32());
        Assert.Equal(1, mixed.GetProperty("failed").GetInt32());
        Assert.Equal("CANNOT_LOCK_SELF", mixed.GetProperty("rows").EnumerateArray().First(r => !r.GetProperty("success").GetBoolean()).GetProperty("errorMessageCode").GetString());
    }

    [Fact]
    public async Task Bulk_ByFilter_AppliesToEveryMatch()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var marker = Unique("bulkf");
        await factory.CreateUserAsync($"{marker}-a@test.local", fullName: marker + " A");
        await factory.CreateUserAsync($"{marker}-b@test.local", fullName: marker + " B");

        var res = await api.SendAsync(HttpMethod.Post, "/api/users/bulk", admin, new { action = "lock", reason = "Test", filter = new { search = marker } });
        Assert.Equal(2, (await TestApi.Json(res)).GetProperty("data").GetProperty("succeeded").GetInt32());
    }

    [Fact]
    public async Task Bulk_WithoutPermission_Returns403()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var viewer = await api.CreateRoleAsync(admin, Unique("viewonly"), ("users.view", "company"));
        var user = await factory.CreateUserAsync($"{Unique("noperm")}@test.local", [viewer]);
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var res = await api.SendAsync(HttpMethod.Post, "/api/users/bulk", token, new { action = "lock", reason = "Test", userIds = new[] { Guid.NewGuid() } });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Export_Csv_HasBom_AndCoversFilter()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var res = await api.SendAsync(HttpMethod.Post, "/api/users/export", admin, new { search = "admin" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var bytes = await res.Content.ReadAsByteArrayAsync();
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
        Assert.Contains(ApiFactory.AdminEmail, Encoding.UTF8.GetString(bytes));
    }

    [Fact]
    public async Task SelfLockout_RemovingOwnRolesManage_IsRefused()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var role = await api.CreateRoleAsync(admin, Unique("rolemgr"), ("roles.view", null), ("roles.manage", null));
        var user = await factory.CreateUserAsync($"{Unique("mgr")}@test.local", [role]);
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);

        var res = await api.SendAsync(HttpMethod.Put, $"/api/roles/{role}", token, new { name = "Renamed " + Unique("x"), permissions = new[] { new { code = "roles.view", scope = (string?)null } } });
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        Assert.Equal("SELF_LOCKOUT", (await TestApi.Json(res)).GetProperty("errorMessageCode").GetString());
    }

    [Fact]
    public async Task RemovingPermission_TakesEffectOnNextRequest_WithSameToken()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var role = await api.CreateRoleAsync(admin, Unique("lister"), ("users.view", "company"));
        var user = await factory.CreateUserAsync($"{Unique("lister")}@test.local", [role]);
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);

        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Get, "/api/users", token)).StatusCode);

        var update = await api.SendAsync(HttpMethod.Put, $"/api/roles/{role}", admin, new { name = "Lister " + Unique("n"), permissions = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        // Same access token, next request: the permission is already gone.
        var after = await api.SendAsync(HttpMethod.Get, "/api/users", token);
        Assert.Equal(HttpStatusCode.Forbidden, after.StatusCode);
    }

    [Fact]
    public async Task MultipleRoles_UseTheWidestScope()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var own = await api.CreateRoleAsync(admin, Unique("own"), ("users.view", "own"));
        var company = await api.CreateRoleAsync(admin, Unique("company"), ("users.view", "company"));

        var narrow = await factory.CreateUserAsync($"{Unique("narrow")}@test.local", [own]);
        var wide = await factory.CreateUserAsync($"{Unique("wide")}@test.local", [own, company]);

        var (narrowToken, _) = await api.LoginAsync(narrow.Email!, ApiFactory.UserPassword);
        var (wideToken, _) = await api.LoginAsync(wide.Email!, ApiFactory.UserPassword);

        var narrowList = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/users", narrowToken))).GetProperty("paging").GetProperty("totalItem").GetInt32();
        var wideList = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/users", wideToken))).GetProperty("paging").GetProperty("totalItem").GetInt32();
        Assert.Equal(1, narrowList);
        Assert.True(wideList > 1);
    }

    [Fact]
    public async Task EndpointWithoutPermission_Returns403_Envelope()
    {
        var api = Api();
        var user = await factory.CreateUserAsync($"{Unique("none")}@test.local");
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var res = await api.SendAsync(HttpMethod.Get, "/api/roles", token);
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal("FORBIDDEN", (await TestApi.Json(res)).GetProperty("errorMessageCode").GetString());
    }

    [Fact]
    public async Task Roles_DuplicateAndHistory()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var name = Unique("manager");
        var source = await api.CreateRoleAsync(admin, name, ("users.view", "department"), ("users.invite", null));

        var dup = await api.SendAsync(HttpMethod.Post, $"/api/roles/{source}/duplicate", admin);
        Assert.Equal(HttpStatusCode.OK, dup.StatusCode);
        var copyId = (await TestApi.Json(dup)).GetProperty("data").GetProperty("id").GetString();
        var detail = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/roles/{copyId}", admin))).GetProperty("data");
        Assert.Equal($"{name} (bản sao)", detail.GetProperty("name").GetString());
        Assert.Equal(2, detail.GetProperty("permissions").GetArrayLength());

        // A second copy gets a numbered name instead of colliding.
        var dup2 = await TestApi.Json(await api.SendAsync(HttpMethod.Post, $"/api/roles/{source}/duplicate", admin));
        var detail2 = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/roles/{dup2.GetProperty("data").GetProperty("id").GetString()}", admin))).GetProperty("data");
        Assert.Equal($"{name} (bản sao) 2", detail2.GetProperty("name").GetString());

        await api.SendAsync(HttpMethod.Put, $"/api/roles/{source}", admin, new { name, permissions = new[] { new { code = "users.view", scope = "company" } } });
        var history = await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/roles/{source}/history", admin));
        Assert.True(history.GetProperty("data").GetArrayLength() >= 1);
        Assert.Contains("role_permissions_changed", history.GetProperty("data").EnumerateArray().Select(i => i.GetProperty("summary").GetString()));
    }

    [Fact]
    public async Task Roles_DuplicateName_Returns409_AndDeleteWithMembersNeedsReplacement()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var name = Unique("Quản lý");
        var role = await api.CreateRoleAsync(admin, name, ("users.view", "company"));

        var clash = await api.SendAsync(HttpMethod.Post, "/api/roles", admin, new { name = name.ToUpperInvariant(), permissions = Array.Empty<object>() });
        Assert.Equal("ROLE_NAME_EXISTS", (await TestApi.Json(clash)).GetProperty("errorMessageCode").GetString());

        await factory.CreateUserAsync($"{Unique("member")}@test.local", [role]);
        var delete = await api.SendAsync(HttpMethod.Delete, $"/api/roles/{role}", admin);
        Assert.Equal(HttpStatusCode.BadRequest, delete.StatusCode);
        Assert.Equal("ROLE_REPLACEMENT_REQUIRED", (await TestApi.Json(delete)).GetProperty("errorMessageCode").GetString());
    }

    [Fact]
    public async Task UpdateUser_ChangesProfileFields()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var user = await factory.CreateUserAsync($"{Unique("edit")}@test.local");
        var res = await api.SendAsync(HttpMethod.Put, $"/api/users/{user.Id}", admin, new { fullName = "Tên Mới", jobTitle = "Kế toán", departmentId = (Guid?)null });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var detail = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/users/{user.Id}", admin))).GetProperty("data");
        Assert.Equal("Tên Mới", detail.GetProperty("fullName").GetString());
        Assert.Equal("Kế toán", detail.GetProperty("jobTitle").GetString());
    }

    [Fact]
    public async Task ResetCredentials_DisablesTwoFactor_RevokesSessions()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var user = await factory.CreateUserAsync($"{Unique("lost")}@test.local");
        var (token, cookie) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);

        var setup = await TestApi.Json(await api.SendAsync(HttpMethod.Post, "/me/2fa/setup", token));
        var secret = setup.GetProperty("data").GetProperty("secretKey").GetString()!;
        var confirm = await api.SendAsync(HttpMethod.Post, "/me/2fa/confirm", token, new { code = Totp.Code(secret) });
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);

        var reset = await api.SendAsync(HttpMethod.Post, $"/api/users/{user.Id}/reset-credentials", admin, new { resetPassword = false, resetTwoFactor = true });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await api.SendAsync(HttpMethod.Post, "/auth/refresh", null, null, cookie)).StatusCode);
        var login = await TestApi.Json(await api.Client.PostAsJsonAsyncCompat("/auth/login", new { email = user.Email, password = ApiFactory.UserPassword, remember = false }));
        Assert.False(login.GetProperty("data").GetProperty("requiresTwoFactor").GetBoolean());
    }

    [Fact]
    public async Task AuditInterceptor_WritesDiff_AndIgnoresSecrets()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var user = await factory.CreateUserAsync($"{Unique("audit")}@test.local", fullName: "Before");
        await api.SendAsync(HttpMethod.Put, $"/api/users/{user.Id}", admin, new { fullName = "After", jobTitle = (string?)null, departmentId = (Guid?)null });

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var logs = db.Set<AuditLog>().Where(a => a.EntityType == "AppUser" && a.EntityId == user.Id.ToString()).ToList();
        var update = logs.First(l => l.Changes != null && l.Changes.Contains("After"));
        using var changes = JsonDocument.Parse(update.Changes!);
        var fields = changes.RootElement.EnumerateArray().Select(c => c.GetProperty("field").GetString()).ToList();
        Assert.Contains("FullName", fields);
        Assert.DoesNotContain("PasswordHash", fields);
        Assert.DoesNotContain("LastActiveAt", fields);
    }
}

internal static class HttpClientCompat
{
    public static Task<HttpResponseMessage> PostAsJsonAsyncCompat(this HttpClient client, string url, object body) =>
        System.Net.Http.Json.HttpClientJsonExtensions.PostAsJsonAsync(client, url, body);
}
