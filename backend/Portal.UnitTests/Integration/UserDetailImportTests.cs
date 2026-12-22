using System.Net;
using System.Text.Json;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class UserDetailImportTests(ApiFactory factory)
{
    private static string Unique(string prefix)
    {
        return $"{prefix}{Guid.NewGuid():N}"[..12];
    }

    private static async Task<string> ErrorCodeAsync(HttpResponseMessage response)
    {
        var json = await TestApi.Json(response);
        return json.GetProperty("errorMessageCode").GetString()!;
    }

    private static async Task<Guid> InviteAsync(TestApi api, string token, string email)
    {
        var response = await api.SendAsync(HttpMethod.Post, "/api/users/invite", token, new { email, fullName = "Detail Person", roleIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await TestApi.Json(response)).GetProperty("data").GetProperty("userId").GetGuid();
    }

    [Fact]
    public async Task Detail_ReturnsProfile_AndLockStoresReason()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var id = (await factory.CreateUserAsync($"{Unique("det")}@test.local")).Id;

        var detail = await api.SendAsync(HttpMethod.Get, $"/api/users/{id}/detail", admin);
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        var data = (await TestApi.Json(detail)).GetProperty("data");
        Assert.Equal("Test User", data.GetProperty("fullName").GetString());

        var noReason = await api.SendAsync(HttpMethod.Post, "/api/users/lock", admin, new { userIds = new[] { id }, locked = true });
        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);

        var locked = await api.SendAsync(HttpMethod.Post, "/api/users/lock", admin, new { userIds = new[] { id }, locked = true, reason = "Left the company" });
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);
        var afterLock = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/users/{id}/detail", admin))).GetProperty("data");
        Assert.Equal("Left the company", afterLock.GetProperty("lockReason").GetString());

        await api.SendAsync(HttpMethod.Post, "/api/users/lock", admin, new { userIds = new[] { id }, locked = false });
        var afterUnlock = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/users/{id}/detail", admin))).GetProperty("data");
        Assert.False(afterUnlock.TryGetProperty("lockReason", out _));
    }

    [Fact]
    public async Task Security_AndSessions_RequireAuthentication_AndKnownUser()
    {
        var api = TestApi.Create(factory);
        var anonymous = await api.SendAsync(HttpMethod.Get, $"/api/users/{Guid.NewGuid()}/security");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var (admin, _) = await api.LoginAdminAsync();
        var missing = await api.SendAsync(HttpMethod.Get, $"/api/users/{Guid.NewGuid()}/security", admin);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var id = await InviteAsync(api, admin, $"{Unique("sec")}@test.local");
        var security = await api.SendAsync(HttpMethod.Get, $"/api/users/{id}/security", admin);
        Assert.Equal(HttpStatusCode.OK, security.StatusCode);
        var data = (await TestApi.Json(security)).GetProperty("data");
        Assert.False(data.GetProperty("twoFactorEnabled").GetBoolean());
        Assert.Equal(0, data.GetProperty("failedLoginsLast30Days").GetInt32());

        var revoke = await api.SendAsync(HttpMethod.Delete, $"/api/users/{id}/sessions/{Guid.NewGuid()}", admin);
        Assert.Equal(HttpStatusCode.NotFound, revoke.StatusCode);
        var revokeAll = await api.SendAsync(HttpMethod.Delete, $"/api/users/{id}/sessions", admin);
        Assert.Equal(HttpStatusCode.OK, revokeAll.StatusCode);
    }

    [Fact]
    public async Task InviteBatch_ReportsLineErrors_AndCreatesNothingUntilClean()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var existing = $"{Unique("have")}@test.local";
        await InviteAsync(api, admin, existing);
        var fresh = $"{Unique("new")}@test.local";

        var bad = await api.SendAsync(HttpMethod.Post, "/api/users/invite-batch", admin, new { emails = new[] { fresh, existing, "not-an-email" } });
        Assert.Equal(HttpStatusCode.OK, bad.StatusCode);
        var errors = (await TestApi.Json(bad)).GetProperty("data").GetProperty("errors").EnumerateArray().ToList();
        Assert.Equal(2, errors.Count);
        Assert.Equal("email_exists", errors[0].GetProperty("code").GetString());
        Assert.Equal(2, errors[0].GetProperty("line").GetInt32());
        Assert.Equal("email_invalid", errors[1].GetProperty("code").GetString());

        var good = await api.SendAsync(HttpMethod.Post, "/api/users/invite-batch", admin, new { emails = new[] { fresh } });
        var result = (await TestApi.Json(good)).GetProperty("data");
        Assert.Equal(1, result.GetProperty("invited").GetInt32());
    }

    [Fact]
    public async Task InviteBatch_RejectsMoreThanTwentyEmails()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var emails = Enumerable.Range(0, 21).Select(i => $"{Unique("many")}{i}@test.local").ToArray();
        var response = await api.SendAsync(HttpMethod.Post, "/api/users/invite-batch", admin, new { emails });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ImportPreview_MarksInvalidAndExistingRows_AndCommitInvitesTheRest()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var existing = $"{Unique("old")}@test.local";
        await InviteAsync(api, admin, existing);
        var fresh = $"{Unique("imp")}@test.local";
        var csv = string.Join('\n',
            "email,ho_ten,vai_tro,ma_phong",
            $"{fresh},Nguyen Van A,,",
            $"{existing},Already Here,,",
            "broken,Someone,,",
            $"{Unique("rl")}@test.local,Role Missing,Khong Co Vai Tro,",
            $"{fresh},Duplicate Row,,");

        var preview = await api.SendAsync(HttpMethod.Post, "/api/users/import/preview", admin, new { content = csv });
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        var data = (await TestApi.Json(preview)).GetProperty("data");
        Assert.Equal(5, data.GetProperty("totalRows").GetInt32());
        Assert.Equal(1, data.GetProperty("toInvite").GetInt32());
        Assert.Equal(1, data.GetProperty("existing").GetInt32());
        Assert.Equal(3, data.GetProperty("invalid").GetInt32());
        var rows = data.GetProperty("rows").EnumerateArray().ToList();
        Assert.Equal(2, rows[0].GetProperty("line").GetInt32());
        Assert.Equal("role_unknown", rows[3].GetProperty("errors")[0].GetProperty("code").GetString());
        Assert.Equal("email_duplicate", rows[4].GetProperty("errors")[0].GetProperty("code").GetString());

        var commit = await api.SendAsync(HttpMethod.Post, "/api/users/import", admin, new { content = csv, existing = "skip" });
        Assert.Equal(HttpStatusCode.OK, commit.StatusCode);
        var result = (await TestApi.Json(commit)).GetProperty("data");
        Assert.Equal(1, result.GetProperty("invited").GetInt32());
        Assert.Equal(1, result.GetProperty("skippedExisting").GetInt32());
        Assert.Equal(3, result.GetProperty("skippedInvalid").GetInt32());
    }

    [Fact]
    public async Task Import_RejectsBadHeaderAndEmptyFile()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();

        var header = await api.SendAsync(HttpMethod.Post, "/api/users/import/preview", admin, new { content = "name,mail\nA,b@c.vn" });
        Assert.Equal(HttpStatusCode.BadRequest, header.StatusCode);
        Assert.Equal("IMPORT_HEADER_INVALID", await ErrorCodeAsync(header));

        var empty = await api.SendAsync(HttpMethod.Post, "/api/users/import/preview", admin, new { content = "email,ho_ten\n" });
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal("IMPORT_EMPTY", await ErrorCodeAsync(empty));
    }

    [Fact]
    public async Task Import_RejectsMoreThanThousandRows()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var lines = new List<string> { "email,ho_ten" };
        for (var i = 0; i < 1001; i++)
        {
            lines.Add($"u{i}@test.local,User {i}");
        }
        var response = await api.SendAsync(HttpMethod.Post, "/api/users/import/preview", admin, new { content = string.Join('\n', lines) });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("IMPORT_TOO_MANY_ROWS", await ErrorCodeAsync(response));
    }

    [Fact]
    public async Task Import_RequiresPermission()
    {
        var api = TestApi.Create(factory);
        var response = await api.SendAsync(HttpMethod.Post, "/api/users/import/preview", null, new { content = "email,ho_ten\na@b.vn,A" });
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
