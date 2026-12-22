using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Infrastructure.Jobs;
using Portal.Infrastructure.Persistence;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class CredentialTests(ApiFactory factory)
{
    private const string Secret = "sk-live-integration-value";

    private TestApi Api()
    {
        return TestApi.Create(factory);
    }

    private static object Spec(string key, string type, bool required = true, bool secret = false)
    {
        return new { label = key, key, type, required, secret };
    }

    private static object Body(string authMode, object[] fields, object[]? values = null, int maxViews = 1, string title = "Payment gateway")
    {
        return new
        {
            title,
            recipientName = "VinaPay",
            recipientEmail = "ops@vinapay.vn",
            authMode,
            expiresAt = DateTime.UtcNow.AddDays(3),
            maxViews,
            notify = new { opened = true, submitted = true, viewed = true, usedUp = true, locked = true },
            fields,
            values = values ?? [],
        };
    }

    private static async Task<JsonElement> Data(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{(int)response.StatusCode}: {text}");
        // Nulls are left out of the JSON, so an error without data has no "data" at all.
        return JsonDocument.Parse(text).RootElement.TryGetProperty("data", out var data) ? data.Clone() : default;
    }

    private static async Task<HttpResponseMessage> Public(TestApi api, string path, string token, object? body = null, string? session = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/public/links/" + path);
        request.Headers.Add("X-Link-Token", token);
        if (session is not null)
        {
            request.Headers.Add("X-Link-Session", session);
        }
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        return await api.Client.SendAsync(request);
    }

    private static string TokenOf(JsonElement created)
    {
        return created.GetProperty("url").GetString()!.Split("/c/")[1];
    }

    private async Task<string> LatestCodeAsync()
    {
        await Task.CompletedTask;
        return factory.Email.Sent.Last(m => m.Kind == EmailKind.CredentialCode).Data["ma_xac_nhan"].Replace(" ", string.Empty);
    }

    /// <summary>An administrator of their own with two-factor on; signed in before it was switched on.</summary>
    private async Task<(string Token, string Key)> RevealerAsync(TestApi api)
    {
        var (admin, _) = await api.LoginAdminAsync();
        var roleId = Guid.Parse(await api.AdminRoleIdAsync(admin));
        var email = $"reveal-{Guid.NewGuid():N}@test.local";
        await factory.CreateUserAsync(email, [roleId]);
        var (token, _) = await api.LoginAsync(email, ApiFactory.UserPassword);
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await users.FindByEmailAsync(email);
        await users.ResetAuthenticatorKeyAsync(user!);
        await users.SetTwoFactorEnabledAsync(user!, true);
        return (token, (await users.GetAuthenticatorKeyAsync(user!))!);
    }

    private async Task<T> Db<T>(Func<AppDbContext, Task<T>> read)
    {
        using var scope = factory.Services.CreateScope();
        return await read(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    [Fact]
    public async Task Menu_ShowsTheFourCredentialPages()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var sections = await Data(await api.SendAsync(HttpMethod.Get, "/me/menu", admin));
        var parent = sections.EnumerateArray().First(s => s.TryGetProperty("sectionKey", out var key) && key.GetString() == "business").GetProperty("items")[0];
        var paths = parent.GetProperty("children").EnumerateArray().Select(c => c.GetProperty("path").GetString()).ToList();
        Assert.Equal(["/admin/credentials/requests", "/admin/credentials/shares", "/admin/credentials/templates", "/admin/credentials/settings"], paths);
    }

    [Fact]
    public async Task RequestLink_IsFilledWithAnEmailCode_AndSecretsStayHidden()
    {
        var api = Api();
        var (revealer, authenticatorKey) = await RevealerAsync(api);
        using var rsa = RSA.Create(2048);
        object[] fields = [Spec("merchant_id", "Text"), Spec("api_key", "Secret"), Spec("public_key", "PublicKey"), Spec("config", "File", secret: true)];
        var created = await Data(await api.SendAsync(HttpMethod.Post, "/api/credentials/requests", revealer, Body("Otp", fields)));
        var id = created.GetProperty("id").GetString();
        var token = TokenOf(created);
        Assert.Equal(22, token.Length);

        var linkGuid = Guid.Parse(id!);
        await Db(async db =>
        {
            var department = new Department { Id = Guid.NewGuid(), Name = "Phòng Công nghệ", Code = $"CN-{Guid.NewGuid():N}"[..12], Path = "/cn-test/" };
            db.Departments.Add(department);
            var creatorId = await db.CredentialLinks.Where(l => l.Id == linkGuid).Select(l => l.CreatedById).SingleAsync();
            var creator = await db.Users.SingleAsync(u => u.Id == creatorId);
            creator.DepartmentId = department.Id;
            return await db.SaveChangesAsync();
        });

        var opened = await Data(await Public(api, "open", token));
        Assert.Equal("ready", opened.GetProperty("state").GetString());
        Assert.Equal("op•••@vinapay.vn", opened.GetProperty("maskedEmail").GetString());
        Assert.Equal("Phòng Công nghệ", opened.GetProperty("creatorDepartment").GetString());

        await Data(await Public(api, "code", token));
        var code = await LatestCodeAsync();
        var mail = factory.Email.Sent.Last(m => m.Kind == EmailKind.CredentialCode);
        Assert.True(mail.SkipAutoBcc);
        using (var scope = factory.Services.CreateScope())
        {
            var renderer = scope.ServiceProvider.GetRequiredService<IEmailTemplateRenderer>();
            var rendered = await renderer.RenderAsync(mail.Kind, "vi", mail.Data);
            Assert.DoesNotContain(mail.Data["ma_xac_nhan"], rendered.Subject);
            Assert.Contains(mail.Data["ma_xac_nhan"], rendered.HtmlBody);
            Assert.Equal(1, rendered.HtmlBody.Split(mail.Data["ma_xac_nhan"]).Length - 1);
        }

        var wrong = await Data(await Public(api, "verify", token, new { code = code == "000000" ? "111111" : "000000" }), HttpStatusCode.BadRequest);
        Assert.Equal(4, wrong.GetProperty("remaining").GetInt32());
        var visit = (await Data(await Public(api, "verify", token, new { code }))).GetProperty("visit");
        var session = visit.GetProperty("sessionToken").GetString()!;

        object[] values =
        [
            new { key = "merchant_id", text = "M-001" },
            new { key = "api_key", text = Secret },
            new { key = "public_key", text = rsa.ExportSubjectPublicKeyInfoPem() },
            new { key = "config", fileName = "app.json", fileBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes("{\"a\":1}")) },
        ];
        var receipt = await Data(await Public(api, "submit", token, new { values }, session));
        Assert.Equal(4, receipt.GetProperty("count").GetInt32());

        // Sent once: the link now looks like any other unusable one.
        await Data(await Public(api, "submit", token, new { values }, session), HttpStatusCode.Unauthorized);
        Assert.Equal("unavailable", (await Data(await Public(api, "open", token))).GetProperty("state").GetString());

        var detail = await Data(await api.SendAsync(HttpMethod.Get, $"/api/credentials/requests/{id}", revealer));
        Assert.Equal("received", detail.GetProperty("status").GetString());
        var shown = detail.GetProperty("fields").EnumerateArray().ToList();
        Assert.Equal("M-001", shown[0].GetProperty("value").GetString());
        Assert.False(shown[1].TryGetProperty("value", out _));
        Assert.StartsWith("RSA 2048", shown[2].GetProperty("keyInfo").GetString());
        Assert.DoesNotContain(Secret, detail.GetRawText());
        Assert.DoesNotContain(Secret, await Db(async db => string.Join("|", await db.CredentialSecrets.Select(s => s.Cipher).ToListAsync())));
        Assert.DoesNotContain(Secret, await Db(async db => string.Join("|", await db.AuditLogs.Select(a => a.Changes).ToListAsync())));

        var secretField = shown[1].GetProperty("id").GetString();
        var refused = await api.SendAsync(HttpMethod.Post, $"/api/credentials/requests/{id}/fields/{secretField}/reveal", revealer, new { code = "000000" });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        var revealed = await Data(await api.SendAsync(HttpMethod.Post, $"/api/credentials/requests/{id}/fields/{secretField}/reveal", revealer, new { code = Totp.Code(authenticatorKey) }));
        Assert.Equal(Secret, revealed.GetProperty("value").GetString());
        var copied = await Data(await api.SendAsync(HttpMethod.Post, $"/api/credentials/requests/{id}/fields/{secretField}/reveal", revealer, new { copy = true }));
        Assert.Equal(Secret, copied.GetProperty("value").GetString());
        var file = await Data(await api.SendAsync(HttpMethod.Post, $"/api/credentials/requests/{id}/fields/{shown[3].GetProperty("id").GetString()}/reveal", revealer, new { code = Totp.Code(authenticatorKey) }));
        Assert.Equal("{\"a\":1}", Encoding.UTF8.GetString(Convert.FromBase64String(file.GetProperty("fileBase64").GetString()!)));

        var purged = await api.SendAsync(HttpMethod.Post, $"/api/credentials/requests/{id}/purge", revealer, new { reason = "no longer needed" });
        Assert.Equal(HttpStatusCode.OK, purged.StatusCode);
        var linkId = Guid.Parse(id!);
        Assert.Equal(0, await Db(db => db.CredentialValues.CountAsync(v => db.CredentialFields.Any(f => f.Id == v.FieldId && f.LinkId == linkId))));
        Assert.Equal(0, await Db(db => db.CredentialSecrets.CountAsync(s => s.Name.StartsWith("cred-" + linkId.ToString("N")))));
    }

    [Fact]
    public async Task TypedValues_AreChecked_AndNumbersAndPassphrasesAreKeptApart()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        object[] fields =
        [
            Spec("port", "Number"),
            new { label = "fee", key = "fee", type = "Number", required = true, numberFormat = "Decimal", decimalPlaces = 2, max = 100 },
            Spec("webhook", "Url"),
            Spec("private_key", "PrivateKey"),
        ];
        var created = await Data(await api.SendAsync(HttpMethod.Post, "/api/credentials/requests", admin, Body("None", fields)));
        var token = TokenOf(created);
        var session = (await Data(await Public(api, "open", token))).GetProperty("visit").GetProperty("sessionToken").GetString();

        using var rsa = RSA.Create(2048);
        var parameters = new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 1000);
        var encrypted = rsa.ExportEncryptedPkcs8PrivateKeyPem("open-sesame", parameters);
        object[] Values(string port, string fee, string url, string key, string? passphrase)
        {
            return
            [
                new { key = "port", text = port },
                new { key = "fee", text = fee },
                new { key = "webhook", text = url },
                new { key = "private_key", text = key, passphrase },
            ];
        }

        var refused = await Public(api, "submit", token, new { values = Values("22.5", "1,255", "http://api.test.local", rsa.ExportSubjectPublicKeyInfoPem(), null) }, session);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        var reasons = await refused.Content.ReadAsStringAsync();
        Assert.Contains("values.port", reasons);
        Assert.Contains("CRED_TOO_MANY_DECIMALS", reasons);
        Assert.Contains("CRED_URL_HTTPS_REQUIRED", reasons);
        Assert.Contains("CRED_PRIVATE_KEY_IS_PUBLIC", reasons);

        var locked = await Public(api, "submit", token, new { values = Values("22", "1,25", "https://api.test.local", encrypted, null) }, session);
        Assert.Contains("CRED_KEY_PASSPHRASE_REQUIRED", await locked.Content.ReadAsStringAsync());

        await Data(await Public(api, "submit", token, new { values = Values("22", "1,25", "https://api.test.local", encrypted, "open-sesame") }, session));
        var linkId = Guid.Parse(created.GetProperty("id").GetString()!);
        var stored = await Db(db => db.CredentialFields.AsNoTracking().Include(f => f.Value).Where(f => f.LinkId == linkId).OrderBy(f => f.SortOrder).ToListAsync());
        Assert.Equal(22m, stored[0].Value!.NumberValue);
        Assert.Equal(1.25m, stored[1].Value!.NumberValue);
        Assert.Null(stored[1].Value!.Text);
        Assert.NotNull(stored[3].Value!.PassphraseSecretName);

        var detail = await Data(await api.SendAsync(HttpMethod.Get, $"/api/credentials/requests/{linkId}", admin));
        Assert.Equal("1.25", detail.GetProperty("fields")[1].GetProperty("value").GetString());
    }

    [Fact]
    public async Task ShareLink_IsDeletedAfterItsLastView()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var created = await Data(await api.SendAsync(HttpMethod.Post, "/api/credentials/shares", admin,
            Body("Passcode", [Spec("password", "Secret")], [new { key = "password", text = Secret }])));
        var token = TokenOf(created);
        var passcode = created.GetProperty("passcode").GetString()!;
        var linkId = Guid.Parse(created.GetProperty("id").GetString()!);

        Assert.Equal("ready", (await Data(await Public(api, "open", token))).GetProperty("state").GetString());
        var visit = (await Data(await Public(api, "verify", token, new { code = passcode.ToLowerInvariant() }))).GetProperty("visit");
        Assert.Equal(Secret, visit.GetProperty("fields")[0].GetProperty("value").GetString());
        Assert.Equal("unavailable", (await Data(await Public(api, "open", token))).GetProperty("state").GetString());

        await Public(api, "leave", token, session: visit.GetProperty("sessionToken").GetString());
        var detail = await Data(await api.SendAsync(HttpMethod.Get, $"/api/credentials/shares/{linkId}", admin));
        Assert.Equal("usedUp", detail.GetProperty("status").GetString());
        Assert.True(detail.GetProperty("contentDeleted").GetBoolean());
        Assert.Single(detail.GetProperty("views").EnumerateArray());
        Assert.Equal(0, await Db(db => db.CredentialSecrets.CountAsync(s => s.Name.StartsWith("cred-" + linkId.ToString("N")))));
    }

    [Fact]
    public async Task WrongCodes_LockTheLink_UntilItIsUnlocked()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var created = await Data(await api.SendAsync(HttpMethod.Post, "/api/credentials/requests", admin, Body("Passcode", [Spec("username", "Text")])));
        var token = TokenOf(created);
        var id = created.GetProperty("id").GetString();

        for (var i = 0; i < 4; i++)
        {
            await Data(await Public(api, "verify", token, new { code = "AAAA-AAAA" }), HttpStatusCode.BadRequest);
        }
        await Data(await Public(api, "verify", token, new { code = "AAAA-AAAA" }), HttpStatusCode.Locked);
        await Data(await Public(api, "verify", token, new { code = created.GetProperty("passcode").GetString() }), HttpStatusCode.Locked);
        Assert.Equal("locked", (await Data(await Public(api, "open", token))).GetProperty("state").GetString());

        var unlocked = await api.SendAsync(HttpMethod.Post, $"/api/credentials/requests/{id}/unlock", admin, new { reason = "checked by phone" });
        Assert.Equal(HttpStatusCode.OK, unlocked.StatusCode);
        Assert.Equal("ready", (await Data(await Public(api, "open", token))).GetProperty("state").GetString());

        var revoked = await api.SendAsync(HttpMethod.Post, $"/api/credentials/requests/{id}/revoke", admin, new { });
        Assert.Equal(HttpStatusCode.OK, revoked.StatusCode);
        Assert.Equal("unavailable", (await Data(await Public(api, "open", token))).GetProperty("state").GetString());
    }

    [Fact]
    public async Task NewPasscode_ReplacesTheOldOne_AndEndsOpenVisits()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var created = await Data(await api.SendAsync(HttpMethod.Post, "/api/credentials/requests", admin, Body("Passcode", [Spec("username", "Text")])));
        var token = TokenOf(created);
        var id = created.GetProperty("id").GetString();
        var old = created.GetProperty("passcode").GetString();

        await Data(await Public(api, "verify", token, new { code = "AAAA-AAAA" }), HttpStatusCode.BadRequest);
        var detail = await Data(await api.SendAsync(HttpMethod.Get, $"/api/credentials/requests/{id}", admin));
        Assert.Equal(1, detail.GetProperty("failedAttempts").GetInt32());

        await Data(await Public(api, "verify", token, new { code = old }));
        var linkId = Guid.Parse(id!);
        Assert.Equal(1, await Db(db => db.CredentialSessions.CountAsync(s => s.LinkId == linkId && s.EndedAt == null)));

        var replaced = await Data(await api.SendAsync(HttpMethod.Post, $"/api/credentials/requests/{id}/passcode", admin));
        Assert.Equal(0, await Db(db => db.CredentialSessions.CountAsync(s => s.LinkId == linkId && s.EndedAt == null)));
        await Data(await Public(api, "verify", token, new { code = old }), HttpStatusCode.BadRequest);
        await Data(await Public(api, "verify", token, new { code = replaced.GetProperty("passcode").GetString() }));
    }

    [Fact]
    public async Task OpenLinkWithoutCheck_AtTheSameMoment_AllGetAVisit()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var created = await Data(await api.SendAsync(HttpMethod.Post, "/api/credentials/requests", admin, Body("None", [Spec("username", "Text")])));
        var token = TokenOf(created);

        var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Public(api, "open", token)));
        foreach (var response in responses)
        {
            var opened = await Data(response);
            Assert.Equal("ready", opened.GetProperty("state").GetString());
            Assert.Equal(JsonValueKind.Object, opened.GetProperty("visit").ValueKind);
        }
    }

    [Fact]
    public async Task OwnScope_HidesOtherPeoplesLinks_AndExpiredSharesAreCleanedUp()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var created = await Data(await api.SendAsync(HttpMethod.Post, "/api/credentials/shares", admin,
            Body("Otp", [Spec("password", "Secret")], [new { key = "password", text = Secret }], title: "Someone else's")));
        var linkId = Guid.Parse(created.GetProperty("id").GetString()!);

        var role = await api.CreateRoleAsync(admin, $"cred-{Guid.NewGuid():N}"[..20], ("credential_shares.view", "own"), ("users.view", "own"));
        var email = $"own-{Guid.NewGuid():N}@test.local";
        await factory.CreateUserAsync(email, [role]);
        var (other, _) = await api.LoginAsync(email, ApiFactory.UserPassword);
        var list = await Data(await api.SendAsync(HttpMethod.Get, "/api/credentials/shares", other));
        Assert.Empty(list.EnumerateArray());
        await Data(await api.SendAsync(HttpMethod.Get, $"/api/credentials/shares/{linkId}", other), HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.SendAsync(HttpMethod.Get, "/api/credentials/requests", other)).StatusCode);

        await Db(db => db.CredentialLinks.Where(l => l.Id == linkId).ExecuteUpdateAsync(s => s.SetProperty(l => l.ExpiresAt, DateTime.UtcNow.AddMinutes(-1))));
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<CredentialJobs>().RunAsync();
        }
        Assert.Equal(0, await Db(db => db.CredentialSecrets.CountAsync(s => s.Name.StartsWith("cred-" + linkId.ToString("N")))));
        Assert.Equal("unavailable", (await Data(await Public(api, "open", TokenOf(created)))).GetProperty("state").GetString());
    }
}
