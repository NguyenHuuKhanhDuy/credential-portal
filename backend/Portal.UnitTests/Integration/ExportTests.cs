using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class ExportTests(ApiFactory factory)
{
    private static string Unique(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..20];

    [Fact]
    public async Task Export_OfSelectedPeople_ContainsOnlyThem_AndOnlyTheChosenColumns()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var picked = await factory.CreateUserAsync($"{Unique("pick")}@test.local", fullName: "Picked Person");
        await factory.CreateUserAsync($"{Unique("other")}@test.local", fullName: "Other Person");

        var res = await api.SendAsync(HttpMethod.Post, "/api/users/export", admin, new { ids = new[] { picked.Id }, includeRoles = false, includeSecurity = false });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var text = Encoding.UTF8.GetString(await res.Content.ReadAsByteArrayAsync());
        Assert.Contains("Picked Person", text);
        Assert.DoesNotContain("Other Person", text);
        Assert.DoesNotContain("Vai trò", text);
        Assert.DoesNotContain("Xác thực 2 lớp", text);
    }

    [Fact]
    public async Task Export_AboveTheRowLimit_RunsInTheBackground_AndNotifiesWithADownloadLink()
    {
        using var small = factory.WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, c) => c.AddInMemoryCollection(new Dictionary<string, string?> { ["Jobs:Export:SyncRowLimit"] = "0" })));
        var api = TestApi.Create(factory);
        var smallApi = new TestApi(small.CreateClient(new() { HandleCookies = false, AllowAutoRedirect = false }));
        var (admin, _) = await api.LoginAdminAsync();

        var res = await smallApi.SendAsync(HttpMethod.Post, "/api/users/export", admin, new { search = "admin" });
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var data = (await TestApi.Json(res)).GetProperty("data");
        Assert.True(data.GetProperty("queued").GetBoolean());

        string? path = null;
        for (var i = 0; i < 40 && path is null; i++)
        {
            var raw = await api.SendAsync(HttpMethod.Get, "/api/notifications?limit=10", admin);
            Assert.True(raw.StatusCode == HttpStatusCode.OK, $"{(int)raw.StatusCode} {await raw.Content.ReadAsStringAsync()}");
            var list = await TestApi.Json(raw);
            path = list.GetProperty("data").GetProperty("items").EnumerateArray()
                .Where(n => n.GetProperty("type").GetString() == "export_ready")
                .Select(n => n.GetProperty("path").GetString())
                .FirstOrDefault();
            if (path is null)
            {
                await Task.Delay(500);
            }
        }
        Assert.NotNull(path);

        var id = path!.Split('/').Last();
        var file = await api.SendAsync(HttpMethod.Get, $"/api/exports/{id}", admin);
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Contains(ApiFactory.AdminEmail, Encoding.UTF8.GetString(await file.Content.ReadAsByteArrayAsync()));

        // Someone else cannot download it.
        var other = await factory.CreateUserAsync($"{Unique("spy")}@test.local");
        var (otherToken, _) = await api.LoginAsync(other.Email!, ApiFactory.UserPassword);
        Assert.Equal(HttpStatusCode.NotFound, (await api.SendAsync(HttpMethod.Get, $"/api/exports/{id}", otherToken)).StatusCode);
    }
}
