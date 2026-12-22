using System.Net;
using System.Text.Json;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class SettingsTests(ApiFactory factory)
{
    private static string Unique(string prefix)
    {
        return $"{prefix}{Guid.NewGuid():N}"[..12];
    }

    private static async Task<JsonElement> LatestAuditAsync(TestApi api, string token, string summary)
    {
        var response = await api.SendAsync(HttpMethod.Get, $"/api/audit-logs?Search={summary}&Page=1&Limit=5", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var rows = (await TestApi.Json(response)).GetProperty("data").EnumerateArray().ToList();
        Assert.NotEmpty(rows);
        var id = rows[0].GetProperty("id").GetGuid();
        var detail = await api.SendAsync(HttpMethod.Get, $"/api/audit-logs/{id}", token);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        return (await TestApi.Json(detail)).GetProperty("data");
    }

    [Fact]
    public async Task Settings_RequirePermission()
    {
        var api = TestApi.Create(factory);
        var anonymous = await api.SendAsync(HttpMethod.Get, "/api/settings");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var user = await factory.CreateUserAsync($"{Unique("set")}@test.local");
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var denied = await api.SendAsync(HttpMethod.Get, "/api/settings", token);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        var deniedSave = await api.SendAsync(HttpMethod.Put, "/api/settings/company", token, new { name = "X", defaultLanguage = "vi", enabledLanguages = new[] { "vi" }, timeZone = "Asia/Ho_Chi_Minh" });
        Assert.Equal(HttpStatusCode.Forbidden, deniedSave.StatusCode);
    }

    [Fact]
    public async Task Company_SaveIsAudited_WithBeforeAndAfter_AndLogoIsMasked()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var name = $"Công ty {Unique("c")}";
        var save = await api.SendAsync(HttpMethod.Put, "/api/settings/company", admin, new { name, logo = "data:image/png;base64,iVBORw0KGgo=", defaultLanguage = "vi", enabledLanguages = new[] { "vi" }, timeZone = "Asia/Ho_Chi_Minh" });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        var data = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/settings", admin))).GetProperty("data");
        Assert.Equal(name, data.GetProperty("company").GetProperty("name").GetString());

        var detail = await LatestAuditAsync(api, admin, "settings_company");
        var changes = detail.GetProperty("changes").EnumerateArray().ToList();
        var nameChange = changes.First(c => c.GetProperty("field").GetString() == "name");
        Assert.Equal(name, nameChange.GetProperty("new").GetString());
        var logoChange = changes.First(c => c.GetProperty("field").GetString() == "logo");
        Assert.True(logoChange.GetProperty("secret").GetBoolean());
        Assert.False(logoChange.TryGetProperty("new", out _));
    }

    [Fact]
    public async Task Company_DefaultLanguageStaysEnabled()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        await api.SendAsync(HttpMethod.Put, "/api/settings/company", admin, new { name = "Công ty", defaultLanguage = "vi", enabledLanguages = new[] { "en" }, timeZone = "Asia/Ho_Chi_Minh" });
        var data = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/settings", admin))).GetProperty("data");
        var languages = data.GetProperty("company").GetProperty("enabledLanguages").EnumerateArray().Select(l => l.GetString()).ToList();
        Assert.Contains("vi", languages);
    }

    [Fact]
    public async Task Security_RejectsUnknownChoices()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var response = await api.SendAsync(HttpMethod.Put, "/api/settings/security", admin, new { passwordMinLength = 10, requireMixedCase = true, blockReuse = true, blockLeaked = true, idleSignOutMinutes = 120, twoFactorRoleIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Maintenance_BlocksOrdinaryUsers_AndLetsAdministratorsIn()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var user = await factory.CreateUserAsync($"{Unique("mnt")}@test.local");
        var (userToken, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);

        var schedule = new { startsAt = DateTime.UtcNow.AddHours(-1), endsAt = DateTime.UtcNow.AddHours(1), message = "Bảo trì", noticeHours = 24, emailOnNotice = true, exemptSystemRoles = true };
        try
        {
            var save = await api.SendAsync(HttpMethod.Put, "/api/settings/maintenance", admin, schedule);
            Assert.Equal(HttpStatusCode.OK, save.StatusCode);
            await Task.Delay(TimeSpan.FromSeconds(11));

            var status = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/system/status"))).GetProperty("data");
            Assert.True(status.GetProperty("inMaintenance").GetBoolean());

            var blocked = await api.SendAsync(HttpMethod.Get, "/api/users", userToken);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, blocked.StatusCode);
            var login = await api.SendAsync(HttpMethod.Post, "/auth/login", null, new { email = user.Email, password = ApiFactory.UserPassword });
            Assert.Equal(HttpStatusCode.ServiceUnavailable, login.StatusCode);

            var allowed = await api.SendAsync(HttpMethod.Get, "/api/settings", admin);
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
            var adminLogin = await api.LoginAdminAsync();
            Assert.False(string.IsNullOrEmpty(adminLogin.Access));
        }
        finally
        {
            await api.SendAsync(HttpMethod.Put, "/api/settings/maintenance", admin, new { startsAt = (DateTime?)null, endsAt = (DateTime?)null, message = (string?)null, noticeHours = 24, emailOnNotice = true, exemptSystemRoles = true });
            await Task.Delay(TimeSpan.FromSeconds(11));
        }
    }

    [Fact]
    public async Task Maintenance_RejectsAnEndBeforeTheStart()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var response = await api.SendAsync(HttpMethod.Put, "/api/settings/maintenance", admin, new { startsAt = DateTime.UtcNow.AddHours(2), endsAt = DateTime.UtcNow.AddHours(1), noticeHours = 24, emailOnNotice = true, exemptSystemRoles = true });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AuditDetail_UnknownId_IsNotFound()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var response = await api.SendAsync(HttpMethod.Get, $"/api/audit-logs/{Guid.NewGuid()}", admin);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
