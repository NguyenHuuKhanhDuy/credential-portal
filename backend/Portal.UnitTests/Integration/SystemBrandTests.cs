namespace Portal.UnitTests.Integration;

[Collection("api")]
public class SystemBrandTests(ApiFactory factory)
{
    [Fact]
    public async Task Status_IsPublic_AndFollowsTheCompanySettings()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var save = await api.SendAsync(HttpMethod.Put, "/api/settings/company", admin, new { name = "Công ty Thử Nghiệm", logo = (string?)null, defaultLanguage = "vi", enabledLanguages = new[] { "vi", "en" }, timeZone = "Asia/Ho_Chi_Minh" });
        Assert.True(save.IsSuccessStatusCode);

        var company = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/system/status"))).GetProperty("data").GetProperty("company");

        Assert.Equal("Công ty Thử Nghiệm", company.GetProperty("name").GetString());
    }
}
