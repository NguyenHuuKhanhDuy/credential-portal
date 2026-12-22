using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

namespace Portal.UnitTests.Integration;

/// <summary>Thin helper around HttpClient for the portal API (JSON envelope, bearer token, refresh cookie).</summary>
public class TestApi(HttpClient client)
{
    public HttpClient Client { get; } = client;

    public static TestApi Create(ApiFactory factory) => new(factory.CreateClient(new() { HandleCookies = false, AllowAutoRedirect = false }));

    public static async Task<JsonElement> Json(HttpResponseMessage response) => JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    public static string? RefreshCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values) ? values.FirstOrDefault(c => c.StartsWith("refresh_token="))?.Split(';')[0] : null;

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token = null, object? body = null, string? cookie = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
            request.Headers.Add("X-Requested-With", "portal-web");
        }
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }
        return await Client.SendAsync(request);
    }

    public async Task<(string Access, string Cookie)> LoginAsync(string email, string password, bool remember = false)
    {
        var response = await Client.PostAsJsonAsync("/auth/login", new { email, password, remember });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = RefreshCookie(response);
        Assert.NotNull(cookie);
        var access = (await Json(response)).GetProperty("data").GetProperty("accessToken").GetString();
        return (access!, cookie!);
    }

    public Task<(string Access, string Cookie)> LoginAdminAsync() => LoginAsync(ApiFactory.AdminEmail, ApiFactory.AdminPassword);

    public async Task<string> AdminRoleIdAsync(string adminToken)
    {
        var roles = await Json(await SendAsync(HttpMethod.Get, "/api/roles", adminToken));
        return roles.GetProperty("data").EnumerateArray().First(r => r.GetProperty("isSystem").GetBoolean() && r.GetProperty("name").GetString() == "Quản trị viên").GetProperty("id").GetString()!;
    }

    public async Task<Guid> CreateRoleAsync(string adminToken, string name, params (string Code, string? Scope)[] permissions)
    {
        var response = await SendAsync(HttpMethod.Post, "/api/roles", adminToken, new { name, permissions = permissions.Select(p => new { code = p.Code, scope = p.Scope }).ToArray() });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Guid.Parse((await Json(response)).GetProperty("data").GetProperty("id").GetString()!);
    }
}

/// <summary>RFC 6238 TOTP (SHA-1, 30 s, 6 digits), the algorithm ASP.NET Core Identity's authenticator provider uses.</summary>
public static class Totp
{
    public static string Code(string base32Secret, DateTime? at = null)
    {
        var key = Base32Decode(base32Secret);
        var step = (long)Math.Floor((at ?? DateTime.UtcNow).Subtract(DateTime.UnixEpoch).TotalSeconds / 30);
        var counter = BitConverter.GetBytes(step);
        Array.Reverse(counter);
        var hash = HMACSHA1.HashData(key, counter);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (binary % 1_000_000).ToString("D6");
    }

    private static byte[] Base32Decode(string input)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = 0;
        var value = 0;
        var output = new List<byte>();
        foreach (var c in input.Replace(" ", string.Empty).TrimEnd('=').ToUpperInvariant())
        {
            value = (value << 5) | alphabet.IndexOf(c);
            bits += 5;
            if (bits >= 8)
            {
                output.Add((byte)((value >> (bits - 8)) & 0xFF));
                bits -= 8;
            }
        }
        return output.ToArray();
    }
}
