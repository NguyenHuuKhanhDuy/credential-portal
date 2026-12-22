using System.Net;
using System.Net.Http.Json;
using Portal.Application.Common.Interfaces;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class EmailChangeTests(ApiFactory factory)
{
    private TestApi Api() => TestApi.Create(factory);

    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..20];

    private async Task<string?> WaitForLinkAsync(string to, EmailKind kind, string? notIn = null)
    {
        for (var i = 0; i < 40; i++)
        {
            var link = factory.Email.Sent.Where(m => m.To == to && m.Kind == kind && m.Data.ContainsKey("link")).Select(m => m.Data["link"]).LastOrDefault(l => l != notIn);
            if (link is not null)
            {
                return link;
            }
            await Task.Delay(500);
        }
        return null;
    }

    private static string TokenOf(string link)
    {
        return Uri.UnescapeDataString(link.Split("token=")[1]);
    }

    private async Task<HttpResponseMessage> LoginRawAsync(string email)
    {
        return await Api().Client.PostAsJsonAsync("/auth/login", new { email, password = ApiFactory.UserPassword, remember = false });
    }

    [Fact]
    public async Task EmailChange_NeedsConfirmation_OldEmailKeepsWorking_NewEmailWorksAfterConfirm()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var user = await factory.CreateUserAsync($"{Unique("old")}@test.local");
        var newEmail = $"{Unique("new")}@test.local";

        var update = await api.SendAsync(HttpMethod.Put, $"/api/users/{user.Id}", admin, new { fullName = user.FullName, email = newEmail });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        // Nothing changed yet: the person still signs in with the old address and the detail shows the request.
        Assert.Equal(HttpStatusCode.OK, (await LoginRawAsync(user.Email!)).StatusCode);
        var detail = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/users/{user.Id}/detail", admin))).GetProperty("data");
        Assert.Equal(user.Email, detail.GetProperty("email").GetString());
        Assert.Equal(newEmail, detail.GetProperty("pendingEmail").GetString());

        var link = await WaitForLinkAsync(newEmail, EmailKind.EmailChange);
        Assert.NotNull(link);
        Assert.Contains(factory.Email.Sent, m => m.To == user.Email && m.Kind == EmailKind.EmailChangeNotice);

        var token = TokenOf(link!);
        var confirm = await api.SendAsync(HttpMethod.Post, "/auth/confirm-email-change", null, new { token });
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginRawAsync(newEmail)).StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, (await LoginRawAsync(user.Email!)).StatusCode);

        // The link works once.
        var again = await api.SendAsync(HttpMethod.Post, "/auth/confirm-email-change", null, new { token });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task EmailChange_ToEmailOfAnotherAccount_IsRejectedWithTheOwnersName()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var owner = await factory.CreateUserAsync($"{Unique("owner")}@test.local");
        var user = await factory.CreateUserAsync($"{Unique("mover")}@test.local");

        var res = await api.SendAsync(HttpMethod.Put, $"/api/users/{user.Id}", admin, new { fullName = user.FullName, email = owner.Email });
        Assert.Equal(HttpStatusCode.Conflict, res.StatusCode);
        var body = await TestApi.Json(res);
        Assert.Equal("USER_EMAIL_TAKEN_BY", body.GetProperty("errorMessageCode").GetString());
        Assert.Contains(owner.FullName, body.GetProperty("errorMessage").GetString());
    }

    [Fact]
    public async Task EmailChange_Resend_ReplacesTheOldLink_AndCancelKillsThePendingChange()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var user = await factory.CreateUserAsync($"{Unique("res")}@test.local");
        var newEmail = $"{Unique("res-new")}@test.local";
        await api.SendAsync(HttpMethod.Put, $"/api/users/{user.Id}", admin, new { fullName = user.FullName, email = newEmail });
        var first = await WaitForLinkAsync(newEmail, EmailKind.EmailChange);
        Assert.NotNull(first);

        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Post, $"/api/users/{user.Id}/email-change/resend", admin)).StatusCode);
        var second = await WaitForLinkAsync(newEmail, EmailKind.EmailChange, first);
        Assert.NotNull(second);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.SendAsync(HttpMethod.Post, "/auth/confirm-email-change", null, new { token = TokenOf(first!) })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Delete, $"/api/users/{user.Id}/email-change", admin)).StatusCode);
        var detail = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/users/{user.Id}/detail", admin))).GetProperty("data");
        Assert.False(detail.TryGetProperty("pendingEmail", out var pending) && pending.ValueKind != System.Text.Json.JsonValueKind.Null);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.SendAsync(HttpMethod.Post, "/auth/confirm-email-change", null, new { token = TokenOf(second!) })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.SendAsync(HttpMethod.Delete, $"/api/users/{user.Id}/email-change", admin)).StatusCode);
    }

    [Fact]
    public async Task ChangeRole_OfYourself_IsRefused()
    {
        var api = Api();
        var (admin, _) = await api.LoginAdminAsync();
        var me = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/me", admin))).GetProperty("data").GetProperty("id").GetString();
        var adminRole = await api.AdminRoleIdAsync(admin);

        var res = await api.SendAsync(HttpMethod.Put, $"/api/users/{me}/roles", admin, new { roleIds = new[] { adminRole } });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal("ROLE_SELF_CHANGE", (await TestApi.Json(res)).GetProperty("errorMessageCode").GetString());
    }
}
