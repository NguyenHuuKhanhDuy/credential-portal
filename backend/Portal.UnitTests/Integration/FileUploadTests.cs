using System.Net;

namespace Portal.UnitTests.Integration;

/// <summary>Uploading an avatar or logo through the real API, stored by the local provider.</summary>
public class FileUploadTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Png = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUg==";

    [Fact]
    public async Task Avatar_IsStoredAsFile_ServedAnonymously_AndReplacedFileIsDeleted()
    {
        var api = TestApi.Create(factory);
        await factory.CreateUserAsync("files@test.local");
        var (token, _) = await api.LoginAsync("files@test.local", ApiFactory.UserPassword);

        var first = await SaveAvatarAsync(api, token, Png);
        Assert.StartsWith("/files/avatars/", first);
        var served = await api.Client.GetAsync(first);
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal("image/png", served.Content.Headers.ContentType!.MediaType);

        // Saving the profile again with the same address keeps the file.
        Assert.Equal(first, await SaveAvatarAsync(api, token, first));

        var second = await SaveAvatarAsync(api, token, Png);
        Assert.NotEqual(first, second);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client.GetAsync(first)).StatusCode);

        await SaveAvatarAsync(api, token, null);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client.GetAsync(second)).StatusCode);
    }

    [Theory]
    [InlineData("data:image/png;base64,AAAA")]
    [InlineData("data:image/svg+xml;base64,PHN2Zz48L3N2Zz4=")]
    [InlineData("data:image/png;base64,***")]
    [InlineData("/files/avatars/00000000000000000000000000000000.png")]
    public async Task Avatar_RefusesContentThatIsNotAnAllowedImage(string value)
    {
        var api = TestApi.Create(factory);
        var (token, _) = await api.LoginAdminAsync();

        var reply = await api.SendAsync(HttpMethod.Put, "/me/profile", token, new { fullName = "Admin", avatarUrl = value });

        Assert.Equal(HttpStatusCode.BadRequest, reply.StatusCode);
    }

    [Fact]
    public async Task Logo_IsStoredAsFile_AndShownOnTheSignInPage()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();

        var save = await api.SendAsync(HttpMethod.Put, "/api/settings/company", admin, new { name = "Files Co", logo = Png, defaultLanguage = "vi", enabledLanguages = new[] { "vi" }, timeZone = "Asia/Ho_Chi_Minh" });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        var status = await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/system/status"));
        var logo = status.GetProperty("data").GetProperty("company").GetProperty("logo").GetString()!;
        Assert.StartsWith("/files/logos/", logo);
        Assert.Equal(HttpStatusCode.OK, (await api.Client.GetAsync(logo)).StatusCode);
    }

    private static async Task<string> SaveAvatarAsync(TestApi api, string token, string? value)
    {
        var reply = await api.SendAsync(HttpMethod.Put, "/me/profile", token, new { fullName = "Files", avatarUrl = value });
        Assert.Equal(HttpStatusCode.OK, reply.StatusCode);
        var me = await api.SendAsync(HttpMethod.Get, "/me", token);
        // A removed avatar is left out of the reply.
        var data = (await TestApi.Json(me)).GetProperty("data");
        return data.TryGetProperty("avatarUrl", out var url) ? url.GetString() ?? string.Empty : string.Empty;
    }
}
