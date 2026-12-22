using System.Net;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class UserFilterTests(ApiFactory factory)
{
    private static string Unique(string prefix)
    {
        return $"{prefix}{Guid.NewGuid():N}"[..14];
    }

    private static async Task<List<string>> EmailsAsync(TestApi api, string token, string query)
    {
        var res = await api.SendAsync(HttpMethod.Get, $"/api/users?limit=100&{query}", token);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var json = await TestApi.Json(res);
        return json.GetProperty("data").EnumerateArray().Select(u => u.GetProperty("email").GetString()!).ToList();
    }

    [Fact]
    public async Task List_FiltersByTwoFactor_AndNeverSignedIn()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var tag = Unique("flt");
        var person = await factory.CreateUserAsync($"{tag}@test.local", fullName: tag);

        var without = await EmailsAsync(api, admin, $"search={tag}&twoFactor=false");
        Assert.Contains(person.Email!, without);
        var with = await EmailsAsync(api, admin, $"search={tag}&twoFactor=true");
        Assert.DoesNotContain(person.Email!, with);
        var never = await EmailsAsync(api, admin, $"search={tag}&lastActive=never");
        Assert.Contains(person.Email!, never);
        var week = await EmailsAsync(api, admin, $"search={tag}&lastActive=week");
        Assert.DoesNotContain(person.Email!, week);
    }

    [Fact]
    public async Task List_ShowsWhenTheInvitationOfAPendingPersonExpires()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var email = $"{Unique("inv")}@test.local";
        var invited = await api.SendAsync(HttpMethod.Post, "/api/users/invite", admin, new { email, fullName = "Pending Filter", roleIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.OK, invited.StatusCode);

        var res = await api.SendAsync(HttpMethod.Get, $"/api/users?search={email}", admin);
        var row = (await TestApi.Json(res)).GetProperty("data").EnumerateArray().Single();
        Assert.True(row.GetProperty("inviteExpiresAt").GetDateTime() > DateTime.UtcNow);
    }

    [Fact]
    public async Task RevokeInvite_RemovesAPendingPerson_AndRefusesAnActiveOne()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var email = $"{Unique("rev")}@test.local";
        var invited = await api.SendAsync(HttpMethod.Post, "/api/users/invite", admin, new { email, fullName = "Revoked Person", roleIds = Array.Empty<Guid>() });
        var id = (await TestApi.Json(invited)).GetProperty("data").GetProperty("userId").GetGuid();

        var revoked = await api.SendAsync(HttpMethod.Delete, $"/api/users/{id}/invitation", admin);
        Assert.Equal(HttpStatusCode.OK, revoked.StatusCode);
        Assert.Empty(await EmailsAsync(api, admin, $"search={email}"));

        var active = await factory.CreateUserAsync($"{Unique("act")}@test.local");
        var refused = await api.SendAsync(HttpMethod.Delete, $"/api/users/{active.Id}/invitation", admin);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
    }
}
