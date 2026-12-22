using System.Net;
using System.Text.Json;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class DepartmentTests(ApiFactory factory)
{
    private static string Unique(string prefix)
    {
        return $"{prefix}{Guid.NewGuid():N}"[..12];
    }

    private static async Task<string> ErrorCodeAsync(HttpResponseMessage response)
    {
        var json = await TestApi.Json(response);
        return json.GetProperty("errorMessageCode").GetString()!;
    }

    private static async Task<Guid> CreateAsync(TestApi api, string token, string name, string code, Guid? parentId = null)
    {
        var response = await api.SendAsync(HttpMethod.Post, "/api/departments", token, new { name, code, parentId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await TestApi.Json(response)).GetProperty("data").GetProperty("id").GetGuid();
    }

    private static async Task<Guid> InviteAsync(TestApi api, string token, Guid departmentId)
    {
        var email = $"{Unique("dep")}@test.local";
        var response = await api.SendAsync(HttpMethod.Post, "/api/users/invite", token, new { email, fullName = "Dept Member", departmentId, roleIds = Array.Empty<Guid>() });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await TestApi.Json(response)).GetProperty("data").GetProperty("userId").GetGuid();
    }

    private static async Task<JsonElement> NodeAsync(TestApi api, string token, Guid id)
    {
        var response = await api.SendAsync(HttpMethod.Get, "/api/departments/tree", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = (await TestApi.Json(response)).GetProperty("data").GetProperty("items");
        return items.EnumerateArray().First(i => i.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Tree_RequiresPermission()
    {
        var api = TestApi.Create(factory);
        var response = await api.SendAsync(HttpMethod.Get, "/api/departments/tree");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Tree_CountsIncludeChildDepartments_AndDepthIsLimited()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var code = Unique("T").ToUpperInvariant();

        var root = await CreateAsync(api, admin, $"Root {code}", code);
        var child = await CreateAsync(api, admin, $"Child {code}", $"{code}-A", root);
        var leaf = await CreateAsync(api, admin, $"Leaf {code}", $"{code}-A-B", child);

        var tooDeep = await api.SendAsync(HttpMethod.Post, "/api/departments", admin, new { name = $"Deep {code}", code = $"{code}-A-B-C", parentId = leaf });
        Assert.Equal(HttpStatusCode.BadRequest, tooDeep.StatusCode);
        Assert.Equal("DEPARTMENT_TOO_DEEP", await ErrorCodeAsync(tooDeep));

        await InviteAsync(api, admin, root);
        await InviteAsync(api, admin, child);
        await InviteAsync(api, admin, leaf);

        var rootNode = await NodeAsync(api, admin, root);
        Assert.Equal(3, rootNode.GetProperty("memberCount").GetInt32());
        Assert.Equal(1, rootNode.GetProperty("directMemberCount").GetInt32());
        Assert.Equal(1, rootNode.GetProperty("childCount").GetInt32());
        Assert.Equal(1, (await NodeAsync(api, admin, leaf)).GetProperty("memberCount").GetInt32());

        var members = await api.SendAsync(HttpMethod.Get, $"/api/departments/{root}/members?includeChildren=true", admin);
        Assert.Equal(3, (await TestApi.Json(members)).GetProperty("data").GetArrayLength());
        var direct = await api.SendAsync(HttpMethod.Get, $"/api/departments/{root}/members?includeChildren=false", admin);
        Assert.Equal(1, (await TestApi.Json(direct)).GetProperty("data").GetArrayLength());
    }

    [Fact]
    public async Task Create_RejectsDuplicateNameAndCode()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var code = Unique("D").ToUpperInvariant();
        await CreateAsync(api, admin, $"Dup {code}", code);

        var sameName = await api.SendAsync(HttpMethod.Post, "/api/departments", admin, new { name = $"dup {code}", code = $"{code}X" });
        Assert.Equal(HttpStatusCode.Conflict, sameName.StatusCode);
        Assert.Equal("DEPARTMENT_NAME_EXISTS", await ErrorCodeAsync(sameName));

        var sameCode = await api.SendAsync(HttpMethod.Post, "/api/departments", admin, new { name = $"Other {code}", code = code.ToLowerInvariant() });
        Assert.Equal(HttpStatusCode.Conflict, sameCode.StatusCode);
        Assert.Equal("DEPARTMENT_CODE_EXISTS", await ErrorCodeAsync(sameCode));

        var invalid = await api.SendAsync(HttpMethod.Post, "/api/departments", admin, new { name = $"Bad {code}", code = "no spaces" });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task Delete_IsBlockedWhileInUse()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var code = Unique("X").ToUpperInvariant();
        var root = await CreateAsync(api, admin, $"Del {code}", code);
        var child = await CreateAsync(api, admin, $"Del child {code}", $"{code}-1", root);
        var memberId = await InviteAsync(api, admin, child);

        var withChild = await api.SendAsync(HttpMethod.Delete, $"/api/departments/{root}", admin);
        Assert.Equal(HttpStatusCode.Conflict, withChild.StatusCode);
        Assert.Equal("DEPARTMENT_NOT_EMPTY", await ErrorCodeAsync(withChild));

        var withMember = await api.SendAsync(HttpMethod.Delete, $"/api/departments/{child}", admin);
        Assert.Equal(HttpStatusCode.Conflict, withMember.StatusCode);
        Assert.Equal("DEPARTMENT_NOT_EMPTY", await ErrorCodeAsync(withMember));

        var move = await api.SendAsync(HttpMethod.Post, $"/api/departments/{root}/move-members", admin, new { userIds = new[] { memberId } });
        Assert.Equal(HttpStatusCode.OK, move.StatusCode);
        Assert.Equal(1, (await TestApi.Json(move)).GetProperty("data").GetProperty("moved").GetInt32());

        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Delete, $"/api/departments/{child}", admin)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await api.SendAsync(HttpMethod.Delete, $"/api/departments/{root}", admin)).StatusCode);
    }

    [Fact]
    public async Task Update_MovesSubtree_RewritesPathsAndRejectsCycles()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var code = Unique("M").ToUpperInvariant();
        var a = await CreateAsync(api, admin, $"A {code}", $"{code}-A");
        var b = await CreateAsync(api, admin, $"B {code}", $"{code}-B", a);
        var c = await CreateAsync(api, admin, $"C {code}", $"{code}-C", b);
        var other = await CreateAsync(api, admin, $"Other {code}", $"{code}-O");

        var cycle = await api.SendAsync(HttpMethod.Put, $"/api/departments/{a}", admin, new { name = $"A {code}", code = $"{code}-A", parentId = c });
        Assert.Equal(HttpStatusCode.BadRequest, cycle.StatusCode);
        Assert.Equal("DEPARTMENT_CYCLE", await ErrorCodeAsync(cycle));

        var tooDeep = await api.SendAsync(HttpMethod.Put, $"/api/departments/{other}", admin, new { name = $"Other {code}", code = $"{code}-O", parentId = c });
        Assert.Equal(HttpStatusCode.BadRequest, tooDeep.StatusCode);

        var moved = await api.SendAsync(HttpMethod.Put, $"/api/departments/{b}", admin, new { name = $"B {code}", code = $"{code}-B", parentId = other });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal(3, (await NodeAsync(api, admin, c)).GetProperty("depth").GetInt32());
        Assert.Equal(0, (await NodeAsync(api, admin, a)).GetProperty("childCount").GetInt32());
        Assert.Equal(1, (await NodeAsync(api, admin, other)).GetProperty("childCount").GetInt32());
    }

    [Fact]
    public async Task Head_MustBeAMember()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var code = Unique("H").ToUpperInvariant();
        var department = await CreateAsync(api, admin, $"Head {code}", code);
        var outsider = await CreateAsync(api, admin, $"Out {code}", $"{code}-O");
        var memberId = await InviteAsync(api, admin, department);
        var strangerId = await InviteAsync(api, admin, outsider);

        var wrong = await api.SendAsync(HttpMethod.Put, $"/api/departments/{department}", admin, new { name = $"Head {code}", code, headUserId = strangerId });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Equal("DEPARTMENT_HEAD_NOT_MEMBER", await ErrorCodeAsync(wrong));

        var ok = await api.SendAsync(HttpMethod.Put, $"/api/departments/{department}", admin, new { name = $"Head {code}", code, headUserId = memberId });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(memberId, (await NodeAsync(api, admin, department)).GetProperty("headId").GetGuid());
    }

    [Fact]
    public async Task MoveMembers_HeadMovingOut_NeedsADecision()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var code = Unique("R").ToUpperInvariant();
        var source = await CreateAsync(api, admin, $"Src {code}", code);
        var child = await CreateAsync(api, admin, $"Sub {code}", $"{code}-S", source);
        var target = await CreateAsync(api, admin, $"Dst {code}", $"{code}-D");
        var head = await InviteAsync(api, admin, source);
        var remaining = await InviteAsync(api, admin, source);
        var stranger = await InviteAsync(api, admin, target);
        var setHead = await api.SendAsync(HttpMethod.Put, $"/api/departments/{source}", admin, new { name = $"Src {code}", code, headUserId = head });
        Assert.Equal(HttpStatusCode.OK, setHead.StatusCode);

        var missing = await api.SendAsync(HttpMethod.Post, $"/api/departments/{target}/move-members", admin, new { userIds = new[] { head } });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal("DEPARTMENT_HEAD_REPLACEMENT_REQUIRED", await ErrorCodeAsync(missing));

        var intoSub = await api.SendAsync(HttpMethod.Post, $"/api/departments/{child}/move-members", admin, new { userIds = new[] { head } });
        Assert.Equal(HttpStatusCode.BadRequest, intoSub.StatusCode);
        Assert.Equal("DEPARTMENT_HEAD_REPLACEMENT_REQUIRED", await ErrorCodeAsync(intoSub));

        var outsider = await api.SendAsync(HttpMethod.Post, $"/api/departments/{target}/move-members", admin, new { userIds = new[] { head }, headReplacements = new[] { new { departmentId = source, userId = (Guid?)stranger } } });
        Assert.Equal(HttpStatusCode.BadRequest, outsider.StatusCode);
        Assert.Equal("DEPARTMENT_HEAD_NOT_MEMBER", await ErrorCodeAsync(outsider));

        var moved = await api.SendAsync(HttpMethod.Post, $"/api/departments/{target}/move-members", admin, new { userIds = new[] { head }, headReplacements = new[] { new { departmentId = source, userId = (Guid?)remaining } } });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal(remaining, (await NodeAsync(api, admin, source)).GetProperty("headId").GetGuid());
    }

    [Fact]
    public async Task MoveMembers_HeadMovingOut_CanLeaveThePositionEmpty()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var code = Unique("E").ToUpperInvariant();
        var source = await CreateAsync(api, admin, $"Src {code}", code);
        var target = await CreateAsync(api, admin, $"Dst {code}", $"{code}-D");
        var head = await InviteAsync(api, admin, source);
        var setHead = await api.SendAsync(HttpMethod.Put, $"/api/departments/{source}", admin, new { name = $"Src {code}", code, headUserId = head });
        Assert.Equal(HttpStatusCode.OK, setHead.StatusCode);

        var moved = await api.SendAsync(HttpMethod.Post, $"/api/departments/{target}/move-members", admin, new { userIds = new[] { head }, headReplacements = new[] { new { departmentId = source, userId = (Guid?)null } } });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        var node = await NodeAsync(api, admin, source);
        var hasHead = node.TryGetProperty("headId", out var headId) && headId.ValueKind != JsonValueKind.Null;
        Assert.False(hasHead);
    }
}
