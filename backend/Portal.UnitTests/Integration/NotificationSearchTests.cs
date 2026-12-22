using System.Net;
using System.Text.Json;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class NotificationSearchTests(ApiFactory factory)
{
    private static string Unique(string prefix)
    {
        return $"{prefix}{Guid.NewGuid():N}"[..12];
    }

    private async Task<(string Token, Guid UserId)> ViewerAsync(TestApi api, string adminToken, params (string Code, string? Scope)[] permissions)
    {
        var role = await api.CreateRoleAsync(adminToken, $"R{Unique("v")}", permissions);
        var user = await factory.CreateUserAsync($"{Unique("nv")}@test.local", [role], "Viewer Person");
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        return (token, user.Id);
    }

    [Fact]
    public async Task Search_ReturnsOnlyWhatTheCallerMayView()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var name = Unique("zq");
        await factory.CreateUserAsync($"{name}@test.local", null, "Zq Searchable");
        await api.CreateRoleAsync(admin, $"Role {name}", ("users.view", "company"));

        var all = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/search?q={name}", admin))).GetProperty("data").GetProperty("groups");
        var kinds = all.EnumerateArray().Select(g => g.GetProperty("kind").GetString()).ToList();
        Assert.Contains("users", kinds);
        Assert.Contains("roles", kinds);

        var (viewer, _) = await ViewerAsync(api, admin, ("users.view", "company"));
        var limited = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/search?q={name}", viewer))).GetProperty("data").GetProperty("groups");
        var limitedKinds = limited.EnumerateArray().Select(g => g.GetProperty("kind").GetString()).ToList();
        Assert.Contains("users", limitedKinds);
        Assert.DoesNotContain("roles", limitedKinds);
    }

    [Fact]
    public async Task Search_FindsPagesWithoutAccents_AndNeverReturnsAudit()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var groups = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/search?q=bao%20tri", admin))).GetProperty("data").GetProperty("groups").EnumerateArray().ToList();
        var pages = groups.First(g => g.GetProperty("kind").GetString() == "pages").GetProperty("items").EnumerateArray().Select(i => i.GetProperty("path").GetString()).ToList();
        Assert.Contains("/admin/settings/maintenance", pages);
        Assert.DoesNotContain(groups, g => g.GetProperty("kind").GetString() == "audit");
    }

    [Fact]
    public async Task LockingSomeone_NotifiesOtherPeopleWhoCanViewUsers_NotTheActor_AndReadStateWorks()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var (viewer, _) = await ViewerAsync(api, admin, ("users.view", "company"));
        var target = await factory.CreateUserAsync($"{Unique("lk")}@test.local");

        var lockResponse = await api.SendAsync(HttpMethod.Post, "/api/users/lock", admin, new { userIds = new[] { target.Id }, locked = true, reason = "Test" });
        Assert.Equal(HttpStatusCode.OK, lockResponse.StatusCode);

        var list = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/notifications?limit=5", viewer))).GetProperty("data");
        Assert.True(list.GetProperty("unreadCount").GetInt32() >= 1);
        var first = list.GetProperty("items").EnumerateArray().First(i => i.GetProperty("type").GetString() == "user_locked");
        Assert.False(first.GetProperty("read").GetBoolean());
        Assert.Equal("Test User", first.GetProperty("args").GetProperty("user").GetString());

        var mark = await api.SendAsync(HttpMethod.Post, $"/api/notifications/{first.GetProperty("id").GetGuid()}/read", viewer);
        Assert.Equal(HttpStatusCode.OK, mark.StatusCode);
        var after = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/notifications?unread=true", viewer))).GetProperty("data");
        Assert.DoesNotContain(after.GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetGuid() == first.GetProperty("id").GetGuid());

        var adminList = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/notifications?limit=50", admin))).GetProperty("data").GetProperty("items").EnumerateArray();
        Assert.DoesNotContain(adminList, i => i.GetProperty("type").GetString() == "user_locked" && i.GetProperty("path").GetString() == $"/admin/users/{target.Id}");
    }

    [Fact]
    public async Task Preferences_OnlyListTypesTheCallerMayReceive_AndMandatoryOnesCannotBeTurnedOff()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var (viewer, _) = await ViewerAsync(api, admin, ("users.view", "company"));

        var items = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me/notification-preferences", viewer))).GetProperty("data").EnumerateArray().ToList();
        var types = items.Select(i => i.GetProperty("type").GetString()).ToList();
        Assert.Contains("user_locked", types);
        Assert.Contains("maintenance", types);
        Assert.DoesNotContain("settings_changed", types);

        var save = await api.SendAsync(HttpMethod.Put, "/me/notification-preferences", viewer, new { items = new object[] { new { type = "user_locked", inApp = false, email = false }, new { type = "maintenance", inApp = false, email = false } } });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        var again = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me/notification-preferences", viewer))).GetProperty("data").EnumerateArray().ToList();
        Assert.False(again.First(i => i.GetProperty("type").GetString() == "user_locked").GetProperty("inApp").GetBoolean());
        Assert.True(again.First(i => i.GetProperty("type").GetString() == "maintenance").GetProperty("inApp").GetBoolean());
    }

    [Fact]
    public async Task Profile_SavesPhone_AndMeReturnsIt()
    {
        var api = TestApi.Create(factory);
        var user = await factory.CreateUserAsync($"{Unique("pf")}@test.local");
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var save = await api.SendAsync(HttpMethod.Put, "/me/profile", token, new { fullName = "Người Mới", phoneNumber = "0912 556 301", avatarUrl = (string?)null });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
        var me = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me", token))).GetProperty("data");
        Assert.Equal("0912 556 301", me.GetProperty("phoneNumber").GetString());
        Assert.Equal("Người Mới", me.GetProperty("fullName").GetString());
    }
}

[Collection("api")]
public class MenuDrivenCatalogTests(ApiFactory factory)
{
    [Fact]
    public async Task PermissionSections_AreNamedAfterMenus_InTheRequestedLanguage()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var groups = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/permissions", admin))).GetProperty("data").EnumerateArray().ToList();
        var users = groups.SelectMany(g => g.GetProperty("permissions").EnumerateArray()).First(p => p.GetProperty("code").GetString() == "users.view");
        Assert.Equal("admin.users", users.GetProperty("section").GetString());
        Assert.Equal("Người dùng", users.GetProperty("sectionName").GetString());
        var templates = groups.SelectMany(g => g.GetProperty("permissions").EnumerateArray()).First(p => p.GetProperty("code").GetString() == "credential_templates.manage");
        Assert.Equal("Mẫu & cài đặt", templates.GetProperty("sectionName").GetString());
    }

    [Fact]
    public async Task Menu_ReturnsSettingsPagesAsChildren_AndHidesSectionOnlyMenus()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var sections = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me/menu", admin))).GetProperty("data").EnumerateArray().ToList();
        var items = sections.SelectMany(s => s.GetProperty("items").EnumerateArray()).ToList();
        var settings = items.First(i => i.GetProperty("key").GetString() == "admin.settings");
        var children = settings.GetProperty("children").EnumerateArray().Select(c => c.GetProperty("path").GetString()).ToList();
        Assert.Equal(["/admin/settings/company", "/admin/settings/security", "/admin/settings/maintenance", "/admin/settings/email-templates"], children);
        Assert.DoesNotContain(items, i => i.GetProperty("key").GetString() == "credentials.manage");
    }
}
