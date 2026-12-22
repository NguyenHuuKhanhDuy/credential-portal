using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Portal.Domain.Entities;
using Portal.Domain.Enums;
using Portal.Infrastructure.Persistence;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class AuthSecurityTests(ApiFactory factory)
{
    private TestApi Api() => TestApi.Create(factory);

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..20];

    private async Task<string> EnableTwoFactorAsync(TestApi api, string token)
    {
        var setup = await TestApi.Json(await api.SendAsync(HttpMethod.Post, "/me/2fa/setup", token));
        var secret = setup.GetProperty("data").GetProperty("secretKey").GetString()!;
        var confirm = await api.SendAsync(HttpMethod.Post, "/me/2fa/confirm", token, new { code = Totp.Code(secret) });
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        return secret;
    }

    [Fact]
    public async Task Responses_CarrySecurityHeaders_AndAreNotCacheable()
    {
        var api = Api();
        var res = await api.Client.PostAsJsonAsync("/auth/login", new { email = "nobody@test.local", password = "wrong-Password-1" });
        Assert.Equal("nosniff", res.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", res.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", res.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("no-store", res.Headers.CacheControl?.ToString() ?? string.Empty);
    }

    [Fact]
    public async Task ErrorResponses_DoNotLeakInternals()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        // A malformed id never reaches a handler, and the body must not contain stack traces or type names.
        var res = await api.SendAsync(HttpMethod.Get, "/api/roles/not-a-guid", admin);
        var text = await res.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Exception", text);
        Assert.DoesNotContain("   at ", text);
    }

    [Fact]
    public async Task Lockout_AfterFiveWrongPasswords_RejectsEvenTheCorrectPassword()
    {
        var api = Api();
        var user = await factory.CreateUserAsync($"{Unique("lockout")}@test.local");
        HttpResponseMessage last = null!;
        for (var i = 0; i < 5; i++)
        {
            last = await api.Client.PostAsJsonAsync("/auth/login", new { email = user.Email, password = "wrong-Password-1", remember = false });
        }
        var body = await TestApi.Json(last);
        Assert.Equal("AUTH_TEMP_LOCKED", body.GetProperty("errorMessageCode").GetString());
        Assert.True(body.GetProperty("data").TryGetProperty("retryAfterSeconds", out _));

        var correct = await api.Client.PostAsJsonAsync("/auth/login", new { email = user.Email, password = ApiFactory.UserPassword, remember = false });
        Assert.NotEqual(HttpStatusCode.OK, correct.StatusCode);
    }

    [Fact]
    public async Task TwoFactor_Login_RequiresCode_AcceptsTotp_AndRecoveryCodeOnlyOnce()
    {
        var api = Api();
        var user = await factory.CreateUserAsync($"{Unique("twofa")}@test.local");
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);

        var setup = await TestApi.Json(await api.SendAsync(HttpMethod.Post, "/me/2fa/setup", token));
        var secret = setup.GetProperty("data").GetProperty("secretKey").GetString()!;
        var confirm = await TestApi.Json(await api.SendAsync(HttpMethod.Post, "/me/2fa/confirm", token, new { code = Totp.Code(secret) }));
        var recovery = confirm.GetProperty("data").GetProperty("recoveryCodes").EnumerateArray().Select(c => c.GetString()!).ToList();
        Assert.Equal(10, recovery.Count);

        // Neither the secret nor the recovery codes can be read from the database.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var stored = await db.UserTokens.Select(t => t.Value ?? string.Empty).ToListAsync();
            Assert.NotEmpty(stored);
            Assert.DoesNotContain(stored, value => value.Contains(secret) || value.Contains(recovery[0]));
        }

        var step1 = await TestApi.Json(await api.Client.PostAsJsonAsync("/auth/login", new { email = user.Email, password = ApiFactory.UserPassword, remember = false }));
        Assert.True(step1.GetProperty("data").GetProperty("requiresTwoFactor").GetBoolean());
        Assert.False(step1.GetProperty("data").TryGetProperty("accessToken", out var leaked) && leaked.ValueKind == System.Text.Json.JsonValueKind.String);
        var challenge = step1.GetProperty("data").GetProperty("challengeToken").GetString()!;

        // The challenge token is not an access token.
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.SendAsync(HttpMethod.Get, "/me", challenge)).StatusCode);

        var wrong = await api.Client.PostAsJsonAsync("/auth/2fa", new { challengeToken = challenge, code = "000000", useRecoveryCode = false });
        Assert.Equal("AUTH_2FA_INVALID", (await TestApi.Json(wrong)).GetProperty("errorMessageCode").GetString());

        var good = await api.Client.PostAsJsonAsync("/auth/2fa", new { challengeToken = challenge, code = Totp.Code(secret), useRecoveryCode = false });
        Assert.Equal(HttpStatusCode.OK, good.StatusCode);
        Assert.NotNull(TestApi.RefreshCookie(good));

        var byRecovery = await api.Client.PostAsJsonAsync("/auth/2fa", new { challengeToken = challenge, code = recovery[0], useRecoveryCode = true });
        Assert.Equal(HttpStatusCode.OK, byRecovery.StatusCode);
        var again = await api.Client.PostAsJsonAsync("/auth/2fa", new { challengeToken = challenge, code = recovery[0], useRecoveryCode = true });
        Assert.NotEqual(HttpStatusCode.OK, again.StatusCode);
    }

    [Fact]
    public async Task RecoveryCodes_Regenerate_InvalidatesTheOldSet()
    {
        var api = Api();
        var user = await factory.CreateUserAsync($"{Unique("regen")}@test.local");
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var setup = await TestApi.Json(await api.SendAsync(HttpMethod.Post, "/me/2fa/setup", token));
        var secret = setup.GetProperty("data").GetProperty("secretKey").GetString()!;
        var confirm = await TestApi.Json(await api.SendAsync(HttpMethod.Post, "/me/2fa/confirm", token, new { code = Totp.Code(secret) }));
        var oldCode = confirm.GetProperty("data").GetProperty("recoveryCodes")[0].GetString()!;

        var wrongPassword = await api.SendAsync(HttpMethod.Post, "/me/2fa/recovery-codes", token, new { password = "not-the-password-1A" });
        Assert.Equal("AUTH_PASSWORD_INCORRECT", (await TestApi.Json(wrongPassword)).GetProperty("errorMessageCode").GetString());

        var regen = await TestApi.Json(await api.SendAsync(HttpMethod.Post, "/me/2fa/recovery-codes", token, new { password = ApiFactory.UserPassword }));
        var fresh = regen.GetProperty("data").GetProperty("recoveryCodes").EnumerateArray().Select(c => c.GetString()).ToList();
        Assert.Equal(10, fresh.Count);
        Assert.DoesNotContain(oldCode, fresh);

        var step1 = await TestApi.Json(await api.Client.PostAsJsonAsync("/auth/login", new { email = user.Email, password = ApiFactory.UserPassword, remember = false }));
        var challenge = step1.GetProperty("data").GetProperty("challengeToken").GetString()!;
        var withOld = await api.Client.PostAsJsonAsync("/auth/2fa", new { challengeToken = challenge, code = oldCode, useRecoveryCode = true });
        Assert.NotEqual(HttpStatusCode.OK, withOld.StatusCode);
        var withNew = await api.Client.PostAsJsonAsync("/auth/2fa", new { challengeToken = challenge, code = fresh[0], useRecoveryCode = true });
        Assert.Equal(HttpStatusCode.OK, withNew.StatusCode);
    }

    [Fact]
    public async Task Refresh_TwoTabsWithinGrace_BothSucceed_WithoutRevokingTheFamily()
    {
        var api = Api();
        var user = await factory.CreateUserAsync($"{Unique("tabs")}@test.local");
        var (_, cookie) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);

        var tab1 = await api.SendAsync(HttpMethod.Post, "/auth/refresh", null, null, cookie);
        var tab2 = await api.SendAsync(HttpMethod.Post, "/auth/refresh", null, null, cookie);
        Assert.Equal(HttpStatusCode.OK, tab1.StatusCode);
        Assert.Equal(HttpStatusCode.OK, tab2.StatusCode);

        // The family is still alive: the newest cookie keeps working.
        var next = await api.SendAsync(HttpMethod.Post, "/auth/refresh", null, null, TestApi.RefreshCookie(tab2));
        Assert.Equal(HttpStatusCode.OK, next.StatusCode);
    }

    [Fact]
    public async Task Sessions_ListAndRevokeOther_AndCannotRevokeSomeoneElses()
    {
        var api = Api();
        var user = await factory.CreateUserAsync($"{Unique("sess")}@test.local");
        var other = await factory.CreateUserAsync($"{Unique("sess")}@test.local");
        var (token1, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var (_, cookie2) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var (otherToken, _) = await api.LoginAsync(other.Email!, ApiFactory.UserPassword);

        var sessions = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me/sessions", token1))).GetProperty("data");
        Assert.Equal(2, sessions.GetArrayLength());
        var notCurrent = sessions.EnumerateArray().First(s => !s.GetProperty("current").GetBoolean()).GetProperty("id").GetString();

        var theirs = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me/sessions", otherToken))).GetProperty("data")[0].GetProperty("id").GetString();
        Assert.Equal(HttpStatusCode.NotFound, (await api.SendAsync(HttpMethod.Delete, $"/me/sessions/{theirs}", token1)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Delete, $"/me/sessions/{notCurrent}", token1)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.SendAsync(HttpMethod.Post, "/auth/refresh", null, null, cookie2)).StatusCode);
    }

    [Fact]
    public async Task Refresh_RememberDevice_Uses30DayCookie_OtherwiseSevenDays()
    {
        var api = Api();
        var user = await factory.CreateUserAsync($"{Unique("remember")}@test.local");
        var remembered = await api.Client.PostAsJsonAsync("/auth/login", new { email = user.Email, password = ApiFactory.UserPassword, remember = true });
        var plain = await api.Client.PostAsJsonAsync("/auth/login", new { email = user.Email, password = ApiFactory.UserPassword, remember = false });

        static DateTimeOffset Expires(HttpResponseMessage r) =>
            DateTimeOffset.Parse(r.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("refresh_token=")).Split(';').Select(p => p.Trim()).First(p => p.StartsWith("expires=", StringComparison.OrdinalIgnoreCase))["expires=".Length..]);

        Assert.InRange((Expires(remembered) - DateTimeOffset.UtcNow).TotalDays, 29, 31);
        Assert.InRange((Expires(plain) - DateTimeOffset.UtcNow).TotalDays, 6, 8);
    }

    [Fact]
    public async Task TwoFactorOverdue_ForAdminRole_DowngradesTokenToStaffScope()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var adminRole = Guid.Parse(await api.AdminRoleIdAsync(admin));
        var user = await factory.CreateUserAsync($"{Unique("overdue")}@test.local", [adminRole]);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var row = await db.Users.FirstAsync(u => u.Id == user.Id);
            row.TwoFactorRequiredBy = DateTime.UtcNow.AddDays(-1);
            await db.SaveChangesAsync();
        }

        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.SendAsync(HttpMethod.Get, "/api/users", token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Get, "/me", token)).StatusCode);

        // After enabling 2FA the next sign-in is a full admin session again.
        var secret = await EnableTwoFactorAsync(api, token);
        var step1 = await TestApi.Json(await api.Client.PostAsJsonAsync("/auth/login", new { email = user.Email, password = ApiFactory.UserPassword, remember = false }));
        var challenge = step1.GetProperty("data").GetProperty("challengeToken").GetString()!;
        var done = await TestApi.Json(await api.Client.PostAsJsonAsync("/auth/2fa", new { challengeToken = challenge, code = Totp.Code(secret), useRecoveryCode = false }));
        var fresh = done.GetProperty("data").GetProperty("accessToken").GetString();
        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Get, "/api/users", fresh)).StatusCode);
    }

    [Fact]
    public async Task TwoFactorWithinDeadline_KeepsAdminAccess()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var adminRole = Guid.Parse(await api.AdminRoleIdAsync(admin));
        var user = await factory.CreateUserAsync($"{Unique("grace")}@test.local", [adminRole]);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var row = await db.Users.FirstAsync(u => u.Id == user.Id);
            row.TwoFactorRequiredBy = DateTime.UtcNow.AddDays(5);
            await db.SaveChangesAsync();
        }
        var (token, _) = await api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Get, "/api/users", token)).StatusCode);
    }

    [Fact]
    public async Task AuditInterceptor_RolledBackTransaction_LeavesNoAuditRow()
    {
        var user = await factory.CreateUserAsync($"{Unique("rollback")}@test.local", fullName: "Keep");
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var before = await db.Set<AuditLog>().CountAsync(a => a.EntityType == "AppUser" && a.EntityId == user.Id.ToString());

        await using (var tx = await db.Database.BeginTransactionAsync())
        {
            var row = await db.Users.FirstAsync(u => u.Id == user.Id);
            row.FullName = "Rolled back";
            await db.SaveChangesAsync();
            await tx.RollbackAsync();
        }

        var after = await db.Set<AuditLog>().CountAsync(a => a.EntityType == "AppUser" && a.EntityId == user.Id.ToString());
        Assert.Equal(before, after);
        Assert.Equal(UserStatus.Active, user.Status);
    }
}

/// <summary>Uses its own host with a tiny login limit, so the 429 behaviour can be asserted without throttling the other tests.</summary>
public class LimitedApiFactory : ApiFactory
{
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        Environment.SetEnvironmentVariable("RateLimiting__LoginPerMinute", "5");
    }
}

public class RateLimitTests : IClassFixture<LimitedApiFactory>
{
    private readonly LimitedApiFactory _factory;

    public RateLimitTests(LimitedApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_Beyond_Limit_Returns429_Envelope_WithRetryAfter()
    {
        var client = _factory.CreateClient(new() { HandleCookies = false });
        HttpResponseMessage last = null!;
        for (var i = 0; i < 7; i++)
        {
            last = await client.PostAsJsonAsync("/auth/login", new { email = "nobody@test.local", password = "wrong-Password-1" });
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, last.StatusCode);
        Assert.Equal("RATE_LIMITED", (await TestApi.Json(last)).GetProperty("errorMessageCode").GetString());
        Assert.True(last.Headers.Contains("Retry-After"));
    }
}
