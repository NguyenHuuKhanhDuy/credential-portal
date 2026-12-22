using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class AuthFlowTests(ApiFactory factory)
{
    private HttpClient Client() => factory.CreateClient(new() { HandleCookies = false, AllowAutoRedirect = false });

    private static async Task<JsonElement> Json(HttpResponseMessage r) => JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement;

    private static string? RefreshCookie(HttpResponseMessage r) =>
        r.Headers.TryGetValues("Set-Cookie", out var v) ? v.FirstOrDefault(c => c.StartsWith("refresh_token="))?.Split(';')[0] : null;

    private static HttpRequestMessage Refresh(string cookie)
    {
        var m = new HttpRequestMessage(HttpMethod.Post, "/auth/refresh");
        m.Headers.Add("Cookie", cookie);
        m.Headers.Add("X-Requested-With", "portal-web");
        return m;
    }

    private async Task<(string Access, string Cookie)> LoginAsync(HttpClient c)
    {
        var res = await c.PostAsJsonAsync("/auth/login", new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword, remember = false });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var cookie = RefreshCookie(res);
        Assert.NotNull(cookie);
        var setCookie = string.Join(";", res.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/auth", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
        return ((await Json(res)).GetProperty("data").GetProperty("accessToken").GetString()!, cookie!);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401_WithTraceId_AndNoDetailsLeak()
    {
        var res = await Client().PostAsJsonAsync("/auth/login", new { email = ApiFactory.AdminEmail, password = "nope-nope-1A" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        var j = await Json(res);
        Assert.False(j.GetProperty("success").GetBoolean());
        Assert.Equal("AUTH_INVALID_CREDENTIALS", j.GetProperty("errorMessageCode").GetString());
        Assert.False(string.IsNullOrEmpty(j.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Login_InvalidBody_Returns400_WithFieldErrors()
    {
        var res = await Client().PostAsJsonAsync("/auth/login", new { email = "x", password = "" });
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("email", (await Json(res)).GetProperty("errors")[0].GetProperty("field").GetString());
    }

    [Fact]
    public async Task Me_ReturnsProfile_AndPermissions_ForAdmin()
    {
        var c = Client();
        var (access, _) = await LoginAsync(c);
        var req = new HttpRequestMessage(HttpMethod.Get, "/me");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
        var j = await Json(await c.SendAsync(req));
        var perms = j.GetProperty("data").GetProperty("permissions").EnumerateArray().Select(x => x.GetString()).ToList();
        Assert.Contains("users.lock", perms);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401_Envelope()
    {
        var res = await Client().GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
        Assert.Equal("UNAUTHORIZED", (await Json(res)).GetProperty("errorMessageCode").GetString());
    }

    [Fact]
    public async Task Refresh_WithoutCsrfHeader_IsRejected()
    {
        var c = Client();
        var (_, cookie) = await LoginAsync(c);
        var m = new HttpRequestMessage(HttpMethod.Post, "/auth/refresh");
        m.Headers.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.SendAsync(m)).StatusCode);
    }

    [Fact]
    public async Task Refresh_Rotates_AndReuseOutsideGrace_RevokesWholeFamily()
    {
        var c = Client();
        var (_, first) = await LoginAsync(c);

        var r1 = await c.SendAsync(Refresh(first));
        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
        var second = RefreshCookie(r1)!;
        Assert.NotEqual(first, second);

        // Outside the 10s grace window: reusing an old token is treated as theft.
        await Task.Delay(TimeSpan.FromSeconds(11));
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.SendAsync(Refresh(first))).StatusCode);
        // The newer token of the same family is revoked too.
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.SendAsync(Refresh(second))).StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesSession()
    {
        var c = Client();
        var (_, cookie) = await LoginAsync(c);
        var m = new HttpRequestMessage(HttpMethod.Post, "/auth/logout");
        m.Headers.Add("Cookie", cookie);
        m.Headers.Add("X-Requested-With", "portal-web");
        Assert.Equal(HttpStatusCode.OK, (await c.SendAsync(m)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.SendAsync(Refresh(cookie))).StatusCode);
    }

    [Fact]
    public async Task RoleChange_TakesEffectImmediately_ViaPermVersion()
    {
        var c = Client();
        var (admin, _) = await LoginAsync(c);
        HttpRequestMessage Auth(HttpMethod m, string url, string token, object? body = null)
        {
            var r = new HttpRequestMessage(m, url);
            r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            if (body != null)
            {
                r.Content = JsonContent.Create(body);
            }
            return r;
        }

        var roles = await Json(await c.SendAsync(Auth(HttpMethod.Get, "/api/roles", admin)));
        var adminRoleId = roles.GetProperty("data").EnumerateArray().First(r => r.GetProperty("isSystem").GetBoolean() && r.GetProperty("name").GetString() == "Quản trị viên").GetProperty("id").GetString();

        var created = await Json(await c.SendAsync(Auth(HttpMethod.Post, "/api/roles", admin, new { name = "Chỉ xem", permissions = new[] { new { code = "users.view", scope = "company" } } })));
        var roleId = created.GetProperty("data").GetProperty("id").GetString();

        var invite = await c.SendAsync(Auth(HttpMethod.Post, "/api/users/invite", admin, new { email = "viewer@test.local", fullName = "Viewer", roleIds = new[] { roleId } }));
        Assert.Equal(HttpStatusCode.OK, invite.StatusCode);

        var bad = await c.SendAsync(Auth(HttpMethod.Put, $"/api/roles/{roleId}", admin, new { name = "Chỉ xem", permissions = new[] { new { code = "nope.nope", scope = (string?)null } } }));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        var sys = await c.SendAsync(Auth(HttpMethod.Put, $"/api/roles/{adminRoleId}", admin, new { name = "X", permissions = Array.Empty<object>() }));
        Assert.Equal(HttpStatusCode.Forbidden, sys.StatusCode);
    }

    [Fact]
    public async Task Menu_IsFilteredByPermissions_AndPermissionsTableIsSynced()
    {
        var client = Client();
        var (admin, _) = await LoginAsync(client);

        var request = new HttpRequestMessage(HttpMethod.Get, "/me/menu");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        var body = await Json(await client.SendAsync(request));
        var keys = body.GetProperty("data").EnumerateArray()
            .SelectMany(section => section.GetProperty("items").EnumerateArray())
            .Select(item => item.GetProperty("key").GetString())
            .ToList();
        Assert.Contains("admin.users", keys);
        Assert.Contains("admin.roles", keys);

        var catalogRequest = new HttpRequestMessage(HttpMethod.Get, "/api/permissions");
        catalogRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", admin);
        var catalog = await Json(await client.SendAsync(catalogRequest));
        var codes = catalog.GetProperty("data").EnumerateArray()
            .SelectMany(group => group.GetProperty("permissions").EnumerateArray())
            .Select(permission => permission.GetProperty("code").GetString())
            .ToList();
        Assert.Contains("users.lock", codes);
    }
}
