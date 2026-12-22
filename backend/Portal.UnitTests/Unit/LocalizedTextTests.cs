using System.Text.Json;
using Portal.Domain.Localization;
using Portal.Infrastructure.Persistence.Converters;
using Xunit;

namespace Portal.UnitTests.Unit;

public class LocalizedTextTests
{
    [Fact]
    public void RoundTrip_KeepsQuotesLineBreaksAndUnicode()
    {
        var text = LocalizedText.Of(("vi", "Xem \"danh sách\"\nvà hồ sơ & 100%"), ("en", "View \"list\"\r\n+ profiles"));
        text.Values["ja"] = "一覧を見る";

        var json = LocalizedTextConverter.Serialize(text);
        var back = LocalizedTextConverter.Deserialize(json);

        Assert.True(text.SameAs(back));
    }

    [Fact]
    public void Serialize_ProducesFlatJsonWithEncodedValues()
    {
        var json = LocalizedTextConverter.Serialize(LocalizedText.Of(("vi", "a b"), ("en", "c\"d")));
        var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json)!;

        Assert.Equal("a%20b", parsed["vi"]);
        Assert.Equal("c%22d", parsed["en"]);
    }

    [Fact]
    public void Localize_FallsBackToDefaultLanguageThenAnyValue()
    {
        var text = LocalizedText.Of(("vi", "xin chào"), ("en", "hello"));

        Assert.Equal("hello", text.Localize("en-US"));
        Assert.Equal("xin chào", text.Localize("ko"));
        Assert.Equal("xin chào", text.Localize(string.Empty));
        Assert.Equal("only", new LocalizedText(new Dictionary<string, string> { ["ja"] = "only" }).Localize("ko"));
    }

    [Fact]
    public void Localize_WithoutLanguage_FollowsTheRequestCulture()
    {
        var text = LocalizedText.Of(("vi", "xin chào"), ("en", "hello"));
        var previous = Thread.CurrentThread.CurrentUICulture;
        try
        {
            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("en");
            Assert.Equal("hello", text.Localize());
            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo("vi");
            Assert.Equal("xin chào", text.Localize());
        }
        finally
        {
            Thread.CurrentThread.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Deserialize_EmptyOrBlankJson_GivesEmptyText()
    {
        Assert.Empty(LocalizedTextConverter.Deserialize("").Values);
        Assert.Equal(string.Empty, LocalizedTextConverter.Deserialize("{}").Localize("vi"));
    }
}
