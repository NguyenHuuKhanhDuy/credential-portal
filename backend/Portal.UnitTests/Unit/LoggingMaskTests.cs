using Portal.Application.Common.Behaviors;
using Portal.Application.Features.Auth.Commands.Login;
using Portal.Application.Features.Auth.Commands.VerifyTwoFactor;

namespace Portal.UnitTests.Unit;

public class LoggingMaskTests
{
    [Fact]
    public void MaskPayload_HidesPasswords_AndKeepsEmail()
    {
        var text = LoggingMaskBehavior<LoginCommand, object>.MaskPayload(new LoginCommand("a@b.vn", "S3cret-Value!", true));
        Assert.DoesNotContain("S3cret-Value!", text);
        Assert.Contains("a@b.vn", text);
        Assert.Contains("***", text);
    }

    [Fact]
    public void MaskPayload_HidesTokensAndCodes()
    {
        var text = LoggingMaskBehavior<VerifyTwoFactorCommand, object>.MaskPayload(new VerifyTwoFactorCommand("challenge-jwt-value", "123456", false));
        Assert.DoesNotContain("challenge-jwt-value", text);
        Assert.DoesNotContain("123456", text);
    }
}
