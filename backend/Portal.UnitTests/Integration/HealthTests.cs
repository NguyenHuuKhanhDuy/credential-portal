using System.Net;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class HealthTests(ApiFactory factory)
{
    [Fact]
    public async Task Health_AnswersWhenTheDatabaseIsReachable()
    {
        var reply = await TestApi.Create(factory).Client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, reply.StatusCode);
    }
}
