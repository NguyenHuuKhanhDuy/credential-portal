using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Portal.Application.Common.Behaviors;
using Portal.Application.Features.Users.Queries.ExportUsers;
using Portal.Application.Permissions;
using Portal.Application.Services;
using Portal.Domain.Enums;
using Portal.Infrastructure.Services;

namespace Portal.UnitTests.Unit;

public class FoundationTests
{
    [Theory]
    [InlineData("vi")]
    [InlineData("en")]
    public void Localization_EveryErrorCode_HasTranslation(string culture)
    {
        Assert.Empty(LocalizationCoverage.Missing(new ResxAppLocalizer(), culture));
    }

    [Fact]
    public void Csv_EscapesQuotes_AndBlocksFormulaInjection()
    {
        Assert.Equal("\"a\"\"b\"", Csv.Cell("a\"b"));
        Assert.Equal("\"'=SUM(A1)\"", Csv.Cell("=SUM(A1)"));
        Assert.Equal("\"'@x\"", Csv.Cell("@x"));
    }

    [Theory]
    [InlineData("Mozilla/5.0 (Windows NT 10.0) Chrome/120 Safari/537", "Chrome · Windows", "desktop")]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 17) Mobile Safari/604", "Safari · iOS", "phone")]
    public void DeviceParser_ReadsBrowserAndOs(string ua, string label, string kind)
    {
        var (l, k) = DeviceParser.Parse(ua);
        Assert.Equal(label, l);
        Assert.Equal(kind, k);
    }

    private record Ping(string Name) : IRequest<BaseResponse>;
    private class PingValidator : AbstractValidator<Ping> { public PingValidator() => RuleFor(x => x.Name).NotEmpty().WithMessage("FIELD_REQUIRED"); }

    [Fact]
    public async Task ValidationBehavior_ReturnsBadRequest_WithoutThrowing()
    {
        var behavior = new ValidationBehavior<Ping, BaseResponse>([new PingValidator()]);
        var res = await behavior.Handle(new Ping(""), _ => Task.FromResult(new BaseResponse().Ok()), default);
        Assert.False(res.Success);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("name", res.Errors![0].Field);
        Assert.Equal("FIELD_REQUIRED", res.Errors[0].ErrorMessageCode);
    }

    [Fact]
    public async Task ValidationBehavior_PassesThrough_WhenValid()
    {
        var behavior = new ValidationBehavior<Ping, BaseResponse>([new PingValidator()]);
        var res = await behavior.Handle(new Ping("x"), _ => Task.FromResult(new BaseResponse().Ok()), default);
        Assert.True(res.Success);
    }

    [Fact]
    public void RefreshTokenHash_IsDeterministic_AndNotRaw()
    {
        var h = RefreshTokenService.Hash("abc");
        Assert.Equal(h, RefreshTokenService.Hash("abc"));
        Assert.NotEqual("abc", h);
        Assert.Equal(64, h.Length);
    }
}
