using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Portal.Infrastructure.Persistence;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class InviteAcceptanceTests(ApiFactory factory)
{
    private static string Unique(string prefix)
    {
        return $"{prefix}{Guid.NewGuid():N}"[..12];
    }

    private async Task<(TestApi Api, string Email, string Token)> InviteAsync(string fullName)
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var email = $"{Unique("inv")}@test.local";
        var invite = await api.SendAsync(HttpMethod.Post, "/api/users/invite", admin, new { email, fullName, roleIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.OK, invite.StatusCode);

        string? link = null;
        for (var i = 0; i < 40 && link is null; i++)
        {
            link = factory.Email.Sent.Where(m => m.To == email).Select(m => m.Data["link"]).FirstOrDefault();
            if (link is null)
            {
                await Task.Delay(500);
            }
        }

        Assert.NotNull(link);
        return (api, email, Uri.UnescapeDataString(link!.Split("token=")[1]));
    }

    [Fact]
    public async Task Accept_RejectsShortPasswords_AndPasswordsContainingPersonalData()
    {
        var (api, email, token) = await InviteAsync("Lan Vo");

        var local = email.Split('@')[0];
        var tooShort = await api.SendAsync(HttpMethod.Post, "/auth/accept-invite", null, new { token, password = "Sapa-2026-m" });
        var hasEmail = await api.SendAsync(HttpMethod.Post, "/auth/accept-invite", null, new { token, password = $"{local}-Sapa-2026" });
        var hasName = await api.SendAsync(HttpMethod.Post, "/auth/accept-invite", null, new { token, password = "Mylanname-2026-Sapa" });
        Assert.Equal(HttpStatusCode.BadRequest, tooShort.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, hasEmail.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, hasName.StatusCode);

        var ok = await api.SendAsync(HttpMethod.Post, "/auth/accept-invite", null, new { token, password = "Sapa-2026-mua" });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
    }

    [Fact]
    public async Task Invitation_ReportsExpired_ButStillAnswersWithTheEmail()
    {
        var (api, email, token) = await InviteAsync("Ngoc Lan");

        var fresh = await TestApi.Json(await api.SendAsync(HttpMethod.Post, "/auth/invitation", null, new { token }));
        Assert.Equal("valid", fresh.GetProperty("data").GetProperty("status").GetString());

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            foreach (var invitation in db.Invitations.Where(i => i.UsedAt == null))
            {
                invitation.ExpiresAt = DateTime.UtcNow.AddDays(-1);
            }

            await db.SaveChangesAsync();
        }

        var expired = await TestApi.Json(await api.SendAsync(HttpMethod.Post, "/auth/invitation", null, new { token }));
        var data = expired.GetProperty("data");
        Assert.Equal("expired", data.GetProperty("status").GetString());
        Assert.Equal(email, data.GetProperty("email").GetString());

        var accept = await api.SendAsync(HttpMethod.Post, "/auth/accept-invite", null, new { token, password = "Sapa-2026-mua" });
        Assert.Equal(HttpStatusCode.BadRequest, accept.StatusCode);
    }

    [Fact]
    public async Task SystemStatus_IsPublic_AndReportsNoMaintenanceByDefault()
    {
        var api = TestApi.Create(factory);
        var response = await api.SendAsync(HttpMethod.Get, "/system/status");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await TestApi.Json(response)).GetProperty("data");
        Assert.False(data.GetProperty("inMaintenance").GetBoolean());
    }
}
