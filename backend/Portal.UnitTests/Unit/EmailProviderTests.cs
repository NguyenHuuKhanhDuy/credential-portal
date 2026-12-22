using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Portal.Application.Common.Interfaces;
using Portal.Application.Options;
using Portal.Infrastructure.Email.Providers;
using Xunit;

namespace Portal.UnitTests.Unit;

public class EmailProviderTests
{
    private sealed class RecordingHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent("{}") };
        }
    }

    private static EmailMessage Message()
    {
        var rendered = new RenderedEmail("Hello", "<p>Hi</p>", "Hi");
        return new EmailMessage("to@example.com", "Ann", "en", EmailKind.Notification, new Dictionary<string, string>(), rendered);
    }

    private static IOptions<EmailOptions> Options(Action<EmailOptions> set)
    {
        var o = new EmailOptions { From = "no-reply@example.com", FromName = "Portal" };
        set(o);
        return Microsoft.Extensions.Options.Options.Create(o);
    }

    [Fact]
    public async Task Resend_PostsBearerRequestWithBothBodies()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var sender = new ResendEmailSender(new HttpClient(handler), Substitute.For<IEmailTemplateRenderer>(), Options(o => o.Resend.ApiKey = "key"), NullLogger<ResendEmailSender>.Instance);

        var result = await sender.SendAsync(Message());

        Assert.True(result.Success);
        Assert.Equal("https://api.resend.com/emails", handler.Request!.RequestUri!.ToString());
        Assert.Equal("Bearer", handler.Request.Headers.Authorization!.Scheme);
        Assert.Contains("\"html\"", handler.Body);
        Assert.Contains("\"text\"", handler.Body);
        Assert.Contains("Portal", handler.Body);
    }

    [Fact]
    public async Task SendGrid_PutsPlainTextBeforeHtml()
    {
        var handler = new RecordingHandler(HttpStatusCode.Accepted);
        var sender = new SendGridEmailSender(new HttpClient(handler), Substitute.For<IEmailTemplateRenderer>(), Options(o => o.SendGrid.ApiKey = "key"), NullLogger<SendGridEmailSender>.Instance);

        var result = await sender.SendAsync(Message());

        Assert.True(result.Success);
        Assert.True(handler.Body!.IndexOf("text/plain", StringComparison.Ordinal) < handler.Body.IndexOf("text/html", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Mailgun_UsesDomainAndBasicAuth()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var sender = new MailgunEmailSender(new HttpClient(handler), Substitute.For<IEmailTemplateRenderer>(), Options(o =>
        {
            o.Mailgun.ApiKey = "key";
            o.Mailgun.Domain = "mg.example.com";
        }), NullLogger<MailgunEmailSender>.Instance);

        var result = await sender.SendAsync(Message());

        Assert.True(result.Success);
        Assert.Equal("https://api.mailgun.net/v3/mg.example.com/messages", handler.Request!.RequestUri!.ToString());
        Assert.Equal("Basic", handler.Request.Headers.Authorization!.Scheme);
    }

    [Fact]
    public async Task ProviderRejection_ReturnsFailedResponseSoTheJobRetries()
    {
        var handler = new RecordingHandler(HttpStatusCode.Unauthorized);
        var sender = new BrevoEmailSender(new HttpClient(handler), Substitute.For<IEmailTemplateRenderer>(), Options(o => o.Brevo.ApiKey = "bad"), NullLogger<BrevoEmailSender>.Instance);

        var result = await sender.SendAsync(Message());

        Assert.False(result.Success);
    }

    private static EmailMessage Multi()
    {
        var rendered = new RenderedEmail("Hello", "<p>Hi</p>", "Hi");
        return new EmailMessage(
            "to@example.com",
            "Ann",
            "en",
            EmailKind.Notification,
            new Dictionary<string, string>(),
            rendered,
            AlsoTo: [new EmailAddress("second@example.com"), new EmailAddress("TO@example.com")],
            Cc: [new EmailAddress("cc@example.com", "Carl")],
            Bcc: [new EmailAddress("bcc@example.com")],
            ReplyTo: new EmailAddress("help@example.com"));
    }

    [Fact]
    public async Task Resend_SendsEveryRecipientOnceWithCcBccAndReplyTo()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var sender = new ResendEmailSender(new HttpClient(handler), Substitute.For<IEmailTemplateRenderer>(), Options(o => o.AlwaysBcc = ["archive@example.com", "bcc@example.com"]), NullLogger<ResendEmailSender>.Instance);

        var result = await sender.SendAsync(Multi());

        Assert.True(result.Success);
        var json = System.Text.Json.JsonDocument.Parse(handler.Body!).RootElement;
        Assert.Equal(2, json.GetProperty("to").GetArrayLength());
        Assert.Equal(1, json.GetProperty("cc").GetArrayLength());
        Assert.Equal(2, json.GetProperty("bcc").GetArrayLength());
        Assert.Equal("help@example.com", json.GetProperty("reply_to").GetString());
    }

    [Fact]
    public async Task SendGrid_PutsAllRecipientsInOnePersonalization()
    {
        var handler = new RecordingHandler(HttpStatusCode.Accepted);
        var sender = new SendGridEmailSender(new HttpClient(handler), Substitute.For<IEmailTemplateRenderer>(), Options(o => { }), NullLogger<SendGridEmailSender>.Instance);

        var result = await sender.SendAsync(Multi());

        Assert.True(result.Success);
        var personalization = System.Text.Json.JsonDocument.Parse(handler.Body!).RootElement.GetProperty("personalizations")[0];
        Assert.Equal(2, personalization.GetProperty("to").GetArrayLength());
        Assert.Equal(1, personalization.GetProperty("cc").GetArrayLength());
        Assert.Equal(1, personalization.GetProperty("bcc").GetArrayLength());
    }

    [Fact]
    public async Task Mailgun_RepeatsTheFieldForEachRecipient()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var sender = new MailgunEmailSender(new HttpClient(handler), Substitute.For<IEmailTemplateRenderer>(), Options(o =>
        {
            o.Mailgun.ApiKey = "key";
            o.Mailgun.Domain = "mg.example.com";
        }), NullLogger<MailgunEmailSender>.Instance);

        await sender.SendAsync(Multi());

        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(handler.Body!, "(^|&)to=").Count);
        Assert.Contains("cc=", handler.Body);
        Assert.Contains("bcc=", handler.Body);
        Assert.Contains("h%3AReply-To=", handler.Body);
    }

    [Fact]
    public async Task ConfiguredReplyTo_IsUsedWhenTheMessageHasNone()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK);
        var sender = new ResendEmailSender(new HttpClient(handler), Substitute.For<IEmailTemplateRenderer>(), Options(o => o.ReplyTo = "team@example.com"), NullLogger<ResendEmailSender>.Instance);

        await sender.SendAsync(Message());

        Assert.Equal("team@example.com", System.Text.Json.JsonDocument.Parse(handler.Body!).RootElement.GetProperty("reply_to").GetString());
    }

    [Theory]
    [InlineData(EmailProvider.Resend)]
    [InlineData(EmailProvider.SendGrid)]
    [InlineData(EmailProvider.Mailgun)]
    [InlineData(EmailProvider.Brevo)]
    [InlineData(EmailProvider.Postmark)]
    [InlineData(EmailProvider.Smtp)]
    public void Validator_RejectsChosenProviderWithoutItsSecret(EmailProvider provider)
    {
        var result = new EmailOptionsValidator().Validate(null, new EmailOptions { Provider = provider });

        Assert.True(result.Failed);
    }

    [Fact]
    public void Validator_AcceptsLoggingWithoutAnySecret()
    {
        var result = new EmailOptionsValidator().Validate(null, new EmailOptions());

        Assert.True(result.Succeeded);
    }
}
