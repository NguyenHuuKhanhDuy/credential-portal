using System.Net;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class PagingTests(ApiFactory factory)
{
    [Fact]
    public async Task List_BindsPagingFromQuery_AndClampsOutOfRangeValues()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();

        var small = await api.SendAsync(HttpMethod.Get, "/api/users?page=1&limit=1", admin);
        Assert.Equal(HttpStatusCode.OK, small.StatusCode);
        var json = await TestApi.Json(small);
        var paging = json.GetProperty("paging");
        Assert.Equal(1, paging.GetProperty("page").GetInt32());
        Assert.Equal(1, paging.GetProperty("limit").GetInt32());
        Assert.True(paging.GetProperty("totalItem").GetInt32() >= 1);
        Assert.Equal(paging.GetProperty("totalItem").GetInt32(), paging.GetProperty("totalPage").GetInt32());
        Assert.Single(json.GetProperty("data").EnumerateArray());

        var clamped = await api.SendAsync(HttpMethod.Get, "/api/users?page=0&limit=5000", admin);
        var clampedPaging = (await TestApi.Json(clamped)).GetProperty("paging");
        Assert.Equal(1, clampedPaging.GetProperty("page").GetInt32());
        Assert.Equal(100, clampedPaging.GetProperty("limit").GetInt32());
    }
}
