using System.Net;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace Portal.UnitTests.Integration;

/// <summary>Live events over the hub, and the version check that stops a save made on an old copy.</summary>
public class RealtimeTests : IClassFixture<ApiFactory>
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);
    private readonly ApiFactory _factory;
    private readonly TestApi _api;

    public RealtimeTests(ApiFactory factory)
    {
        _factory = factory;
        _api = TestApi.Create(factory);
    }

    private async Task<(HubConnection Hub, Channel<(string Name, JsonElement Data)> Events)> ConnectAsync(string token)
    {
        var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(_factory.Server.BaseAddress, "hubs/realtime"), o =>
            {
                o.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
                o.Transports = HttpTransportType.LongPolling;
                o.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();
        var events = Channel.CreateUnbounded<(string, JsonElement)>();
        foreach (var name in new[] { "session.revoked", "permissions.changed", "entity.changed", "notification.new" })
        {
            hub.On<JsonElement>(name, data => events.Writer.TryWrite((name, data)));
        }
        await hub.StartAsync();
        return (hub, events);
    }

    private static async Task<JsonElement> WaitForAsync(Channel<(string Name, JsonElement Data)> events, string name)
    {
        using var timeout = new CancellationTokenSource(Patience);
        while (true)
        {
            var item = await events.Reader.ReadAsync(timeout.Token);
            if (item.Name == name)
            {
                return item.Data;
            }
        }
    }

    private async Task<int> RoleVersionAsync(string token, Guid roleId)
    {
        var role = await TestApi.Json(await _api.SendAsync(HttpMethod.Get, $"/api/roles/{roleId}", token));
        return role.GetProperty("data").GetProperty("version").GetInt32();
    }

    [Fact]
    public async Task Changing_a_role_reaches_watchers_and_members_and_refuses_the_old_copy()
    {
        var (admin, _) = await _api.LoginAdminAsync();
        var roleId = await _api.CreateRoleAsync(admin, "Realtime role", ("users.view", "company"));
        var member = await _factory.CreateUserAsync("rt-member@test.local", [roleId]);
        var (memberToken, _) = await _api.LoginAsync(member.Email!, ApiFactory.UserPassword);

        var (watcher, watched) = await ConnectAsync(admin);
        var (memberHub, memberEvents) = await ConnectAsync(memberToken);
        await watcher.InvokeAsync("Watch", "role", roleId.ToString());
        var version = await RoleVersionAsync(admin, roleId);

        var body = new { name = "Realtime role", permissions = new[] { new { code = "users.view", scope = (string?)"company" }, new { code = "roles.view", scope = (string?)null } }, version };
        var saved = await _api.SendAsync(HttpMethod.Put, $"/api/roles/{roleId}", admin, body);
        Assert.True(saved.IsSuccessStatusCode, await saved.Content.ReadAsStringAsync());

        var change = await WaitForAsync(watched, "entity.changed");
        Assert.Equal("role", change.GetProperty("type").GetString());
        Assert.Equal(version + 1, change.GetProperty("version").GetInt32());
        await WaitForAsync(memberEvents, "permissions.changed");

        var stale = await _api.SendAsync(HttpMethod.Put, $"/api/roles/{roleId}", admin, body);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("STALE_VERSION", (await TestApi.Json(stale)).GetProperty("errorMessageCode").GetString());

        await watcher.DisposeAsync();
        await memberHub.DisposeAsync();
    }

    [Fact]
    public async Task Saving_without_a_change_keeps_the_version()
    {
        var (admin, _) = await _api.LoginAdminAsync();
        var roleId = await _api.CreateRoleAsync(admin, "Unchanged role", ("users.view", "company"));
        var version = await RoleVersionAsync(admin, roleId);

        var body = new { name = "Unchanged role", permissions = new[] { new { code = "users.view", scope = "company" } }, version };
        var saved = await _api.SendAsync(HttpMethod.Put, $"/api/roles/{roleId}", admin, body);
        Assert.True(saved.IsSuccessStatusCode, await saved.Content.ReadAsStringAsync());

        Assert.Equal(version, await RoleVersionAsync(admin, roleId));
    }

    [Fact]
    public async Task Signing_in_does_not_change_the_version_of_the_account()
    {
        var user = await _factory.CreateUserAsync("rt-signin@test.local");
        var (first, _) = await _api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var before = (await TestApi.Json(await _api.SendAsync(HttpMethod.Get, "/me", first))).GetProperty("data").GetProperty("version").GetInt32();

        var (second, _) = await _api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var after = (await TestApi.Json(await _api.SendAsync(HttpMethod.Get, "/me", second))).GetProperty("data").GetProperty("version").GetInt32();

        Assert.Equal(before, after);
    }

    [Fact]
    public async Task The_first_save_of_a_settings_group_is_announced()
    {
        var (admin, _) = await _api.LoginAdminAsync();
        var (watcher, watched) = await ConnectAsync(admin);
        await watcher.InvokeAsync("Watch", "settings", "company");

        var body = new { name = "Realtime Co", logo = (string?)null, defaultLanguage = "vi", enabledLanguages = new[] { "vi", "en" }, timeZone = "Asia/Ho_Chi_Minh", version = 0 };
        var saved = await _api.SendAsync(HttpMethod.Put, "/api/settings/company", admin, body);
        Assert.True(saved.IsSuccessStatusCode, await saved.Content.ReadAsStringAsync());

        var change = await WaitForAsync(watched, "entity.changed");
        Assert.Equal("settings", change.GetProperty("type").GetString());
        Assert.Equal(1, change.GetProperty("version").GetInt32());
        await watcher.DisposeAsync();
    }

    [Fact]
    public async Task Locking_an_account_tells_its_open_browser()
    {
        var (admin, _) = await _api.LoginAdminAsync();
        var user = await _factory.CreateUserAsync("rt-locked@test.local");
        var (token, _) = await _api.LoginAsync(user.Email!, ApiFactory.UserPassword);
        var (hub, events) = await ConnectAsync(token);

        var locked = await _api.SendAsync(HttpMethod.Post, "/api/users/lock", admin, new { userIds = new[] { user.Id }, locked = true, reason = "test" });
        Assert.Equal(HttpStatusCode.OK, locked.StatusCode);

        var revoked = await WaitForAsync(events, "session.revoked");
        Assert.Equal("user_locked", revoked.GetProperty("reason").GetString());
        await hub.DisposeAsync();
    }
}
