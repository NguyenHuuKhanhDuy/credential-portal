using System.Net;
using System.Text.Json;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class DashboardTests(ApiFactory factory)
{
    private static string Unique(string prefix)
    {
        return $"{prefix}{Guid.NewGuid():N}"[..12];
    }

    [Fact]
    public async Task Dashboard_RequiresSignIn()
    {
        var api = TestApi.Create(factory);
        var response = await api.SendAsync(HttpMethod.Get, "/api/dashboard");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_SeesWidgetsAndSetupProgress()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();

        var response = await api.SendAsync(HttpMethod.Get, "/api/dashboard", admin);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = (await TestApi.Json(response)).GetProperty("data");

        Assert.True(data.GetProperty("users").GetProperty("total").GetInt32() >= 1);
        Assert.Equal(JsonValueKind.Array, data.GetProperty("recentActivity").ValueKind);

        // The card hides itself once every step is done, and other tests in the shared database can finish them all.
        if (data.TryGetProperty("setup", out var setup) && setup.ValueKind != JsonValueKind.Null)
        {
            Assert.Equal(4, setup.GetProperty("total").GetInt32());
            Assert.Equal(4, setup.GetProperty("steps").GetArrayLength());
            Assert.Contains(setup.GetProperty("steps").EnumerateArray(), s => s.GetProperty("key").GetString() == "company");
            Assert.DoesNotContain(setup.GetProperty("steps").EnumerateArray(), s => s.GetProperty("key").GetString() == "email");
        }
    }

    [Fact]
    public async Task UserWithoutPermissions_GetsNoRestrictedWidgets()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var email = $"{Unique("dash")}@test.local";
        var invite = await api.SendAsync(HttpMethod.Post, "/api/users/invite", admin, new { email, fullName = "Plain Person", roleIds = Array.Empty<Guid>() });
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
        var token = Uri.UnescapeDataString(link!.Split("token=")[1]);
        var accept = await api.SendAsync(HttpMethod.Post, "/auth/accept-invite", null, new { token, password = "Sapa-2026-mua" });
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
        var (access, _) = await api.LoginAsync(email, "Sapa-2026-mua");

        var data = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/dashboard", access))).GetProperty("data");
        // Null members are left out of the payload.
        foreach (var name in new[] { "users", "recentActivity", "setup" })
        {
            Assert.True(!data.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null, name);
        }

        Assert.Empty(data.GetProperty("todos").EnumerateArray());
    }
}
