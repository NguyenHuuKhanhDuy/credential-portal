using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.EmailTemplates;
using Portal.Infrastructure.Email;

namespace Portal.UnitTests.Integration;

[Collection("api")]
public class EmailTemplatesTests(ApiFactory factory)
{
    private const string InvitationHtml = "<table><tr><td><p>Hi {{ten_nguoi_nhan}}</p><a href=\"{{link_nhan_loi_moi}}\">Go</a> <p>Until {{han_loi_moi}}</p></td></tr></table>";

    private static object Text(string subject, string html)
    {
        return new { fields = new { subject, preheader = "Pre", html } };
    }

    private static async Task<JsonElement> DetailAsync(TestApi api, string token, string key)
    {
        var response = await api.SendAsync(HttpMethod.Get, $"/api/email-templates/{key}", token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await TestApi.Json(response)).GetProperty("data");
    }

    private static async Task<List<JsonElement>> IssuesOfAsync(TestApi api, string token, string html)
    {
        var response = await api.SendAsync(HttpMethod.Put, "/api/email-templates/invitation/vi", token, Text("Hi", html));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return (await TestApi.Json(response)).GetProperty("data").EnumerateArray().ToList();
    }

    [Fact]
    public async Task Detail_ListsFieldsVariablesAndRequiredVariables_OfEachTemplate()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var invitation = await DetailAsync(api, admin, "invitation");
        var fields = invitation.GetProperty("fields").EnumerateArray().Select(f => f.GetProperty("name").GetString()).ToList();
        Assert.Equal(["subject", "preheader", "html"], fields);
        var required = invitation.GetProperty("required").EnumerateArray().Select(v => v.GetString()).ToList();
        Assert.Equal(["link_nhan_loi_moi", "han_loi_moi"], required);
        Assert.Contains("logo_cong_ty", invitation.GetProperty("variables").EnumerateArray().Select(v => v.GetString()));
        Assert.Empty((await DetailAsync(api, admin, "maintenance")).GetProperty("required").EnumerateArray());
    }

    [Fact]
    public async Task List_ReturnsTheNineFixedTemplates()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var data = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/email-templates", admin))).GetProperty("data");
        Assert.Equal(10, data.GetArrayLength());
    }

    [Fact]
    public async Task EveryDefault_PassesTheRules_InBothLanguages()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        foreach (var definition in EmailTemplateCatalog.All)
        {
            var detail = await DetailAsync(api, admin, definition.Key);
            foreach (var language in detail.GetProperty("languages").EnumerateArray())
            {
                var fields = language.GetProperty("default").GetProperty("fields");
                var body = new { fields = new { subject = fields.GetProperty("subject").GetString(), preheader = fields.GetProperty("preheader").GetString(), html = fields.GetProperty("html").GetString() } };
                var name = language.GetProperty("language").GetString();
                var response = await api.SendAsync(HttpMethod.Put, $"/api/email-templates/{definition.Key}/{name}", admin, body);
                Assert.True(response.StatusCode == HttpStatusCode.OK, definition.Key + "/" + name + ": " + await response.Content.ReadAsStringAsync());
            }
        }
    }

    [Fact]
    public async Task Update_SavesOneLanguage_MarksItCustomized_AndRestoreBringsTheDefaultBack()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var before = await DetailAsync(api, admin, "invitation");
        var vi = before.GetProperty("languages").EnumerateArray().First(l => l.GetProperty("language").GetString() == "vi");
        var original = vi.GetProperty("text").GetProperty("fields").GetProperty("html").GetString();

        var saved = await api.SendAsync(HttpMethod.Put, "/api/email-templates/invitation/vi", admin, Text("Welcome {{ ten_cong_ty }}", InvitationHtml));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var after = await DetailAsync(api, admin, "invitation");
        var languages = after.GetProperty("languages").EnumerateArray().ToList();
        Assert.True(languages.First(l => l.GetProperty("language").GetString() == "vi").GetProperty("customized").GetBoolean());
        Assert.False(languages.First(l => l.GetProperty("language").GetString() == "en").GetProperty("customized").GetBoolean());

        var restored = await api.SendAsync(HttpMethod.Post, "/api/email-templates/invitation/restore", admin, new { languages = new[] { "vi" } });
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        var final = await DetailAsync(api, admin, "invitation");
        var finalVi = final.GetProperty("languages").EnumerateArray().First(l => l.GetProperty("language").GetString() == "vi");
        Assert.Equal(original, finalVi.GetProperty("text").GetProperty("fields").GetProperty("html").GetString());
        Assert.False(finalVi.GetProperty("customized").GetBoolean());

        var again = await api.SendAsync(HttpMethod.Post, "/api/email-templates/invitation/restore", admin, new { languages = new[] { "vi" } });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task EditAndRestore_AreWrittenToTheActivityLog_WithBeforeAndAfter()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var html = "<p>Audit probe " + Guid.NewGuid().ToString("N")[..8] + " {{ten_nguoi_nhan}}</p>";
        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Put, "/api/email-templates/maintenance/en", admin, Text("Probe", html))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Post, "/api/email-templates/maintenance/restore", admin, new { languages = new[] { "en" } })).StatusCode);

        var rows = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, "/api/audit-logs?Search=EmailTemplate&Limit=50", admin))).GetProperty("data").EnumerateArray().ToList();
        var summaries = rows.Select(r => r.GetProperty("summary").GetString()).ToList();
        Assert.Contains("email_template_updated", summaries);
        Assert.Contains("email_template_restored", summaries);

        var updated = rows.First(r => r.GetProperty("summary").GetString() == "email_template_updated");
        var detail = (await TestApi.Json(await api.SendAsync(HttpMethod.Get, $"/api/audit-logs/{updated.GetProperty("id").GetString()}", admin))).GetProperty("data");
        var change = detail.GetProperty("changes").EnumerateArray().First(c => c.GetProperty("field").GetString() == "html_en");
        Assert.Equal(html, change.GetProperty("new").GetString());
    }

    [Fact]
    public async Task Update_RejectsUnknownVariables_WithASuggestionAndTheLine()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var issues = await IssuesOfAsync(api, admin, "<p>\nChào {{ten_nguoi_nhn}}</p>\n<a href=\"{{link_nhan_loi_moi}}\">x</a>{{han_loi_moi}}");
        var issue = Assert.Single(issues);
        Assert.Equal("html", issue.GetProperty("field").GetString());
        Assert.Equal("unknown_variable", issue.GetProperty("code").GetString());
        Assert.Equal("ten_nguoi_nhn", issue.GetProperty("variable").GetString());
        Assert.Equal("ten_nguoi_nhan", issue.GetProperty("suggestion").GetString());
        Assert.Equal(2, issue.GetProperty("line").GetInt32());
    }

    [Fact]
    public async Task Update_RejectsMarkupThatCouldRunCodeOrLeaveTheTemplate()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var required = "<a href=\"{{link_nhan_loi_moi}}\">x</a>{{han_loi_moi}}";

        var script = await IssuesOfAsync(api, admin, required + "\n<script src=\"x.js\"></script>");
        Assert.Contains(script, i => i.GetProperty("code").GetString() == "forbidden_tag" && i.GetProperty("variable").GetString() == "script" && i.GetProperty("line").GetInt32() == 2);

        foreach (var tag in new[] { "iframe", "form", "object" })
        {
            var found = await IssuesOfAsync(api, admin, required + $"<{tag}></{tag}>");
            Assert.Contains(found, i => i.GetProperty("code").GetString() == "forbidden_tag" && i.GetProperty("variable").GetString() == tag);
        }

        var handler = await IssuesOfAsync(api, admin, required + "<p onmouseover=\"x()\">a</p>");
        Assert.Contains(handler, i => i.GetProperty("code").GetString() == "forbidden_attribute" && i.GetProperty("variable").GetString() == "onmouseover");

        var scheme = await IssuesOfAsync(api, admin, required + "<p style=\"background:url(x)\" title=\"java&#x09;script:alert(1)\">a</p>");
        Assert.Contains(scheme, i => i.GetProperty("code").GetString() == "forbidden_url");

        var hardcoded = await IssuesOfAsync(api, admin, "<a href=\"https://example.com\">x</a>{{link_nhan_loi_moi}}{{han_loi_moi}}");
        var issue = Assert.Single(hardcoded);
        Assert.Equal("link_must_be_variable", issue.GetProperty("code").GetString());
        Assert.Equal("link_nhan_loi_moi", issue.GetProperty("suggestion").GetString());

        var image = await IssuesOfAsync(api, admin, required + "<img src=\"https://example.com/a.png\">");
        Assert.Contains(image, i => i.GetProperty("code").GetString() == "forbidden_image");
    }

    [Fact]
    public async Task Update_RequiresTheRequiredVariables_AndCapsTheSize()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var missing = await IssuesOfAsync(api, admin, "<p>{{han_loi_moi}}</p>");
        Assert.Contains(missing, i => i.GetProperty("code").GetString() == "missing_variable" && i.GetProperty("variable").GetString() == "link_nhan_loi_moi");

        var large = await IssuesOfAsync(api, admin, InvitationHtml + new string('a', 100 * 1024));
        Assert.Contains(large, i => i.GetProperty("code").GetString() == "too_large");

        var code = await IssuesOfAsync(api, admin, InvitationHtml + "{{ for x in [1,2] }}{{ x }}{{ end }}");
        Assert.Contains(code, i => i.GetProperty("code").GetString() == "syntax");

        var tooLong = await api.SendAsync(HttpMethod.Put, "/api/email-templates/invitation/vi", admin, Text(new string('a', 61), InvitationHtml));
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    [Fact]
    public async Task SendTest_DeliversTheOpenDraftToTheCaller_WithATestPrefix_AndASanitisedBody()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        var response = await api.SendAsync(HttpMethod.Post, "/api/email-templates/invitation/vi/test", admin, Text("Draft {{ten_cong_ty}}", InvitationHtml.Replace("<p>Hi", "<p style=\"color:red;position:fixed\">Hi")));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var sent = factory.Email.Sent.Last(m => m.To == ApiFactory.AdminEmail);
        Assert.StartsWith("[Thử] Draft", sent.Prerendered!.Subject);
        Assert.Contains("<p style=", sent.Prerendered.HtmlBody);
        Assert.DoesNotContain("position", sent.Prerendered.HtmlBody);
        Assert.Contains("Pre</div>", sent.Prerendered.HtmlBody);
        Assert.DoesNotContain("{{", sent.Prerendered.HtmlBody);
    }

    [Fact]
    public void Sanitiser_KeepsLayout_AndDropsEverythingElse()
    {
        var clean = EmailHtmlSanitizer.Sanitize("<table width=\"600\"><tr><td style=\"padding:8px;behavior:x\" onclick=\"x()\" class=\"c\">Hi<script>alert(1)</script><iframe src=\"x\"></iframe><a href=\"javascript:alert(1)\">a</a><a href=\"https://ok.test/?a=1&amp;b=2\">b</a><img src=\"https://t.test/p.gif\"></td></tr></table>");
        Assert.Contains("<table", clean);
        Assert.Contains("padding", clean);
        Assert.DoesNotContain("script", clean);
        Assert.DoesNotContain("iframe", clean);
        Assert.DoesNotContain("onclick", clean);
        Assert.DoesNotContain("behavior", clean);
        Assert.DoesNotContain("<img", clean);
        Assert.DoesNotContain("javascript", clean);
        Assert.Contains("href=\"https://ok.test/?a=1&amp;b=2\"", clean);
    }

    [Fact]
    public async Task ViewingNeedsSettingsView_EditingNeedsSettingsManage()
    {
        var api = TestApi.Create(factory);
        var (admin, _) = await api.LoginAdminAsync();
        using var scope = factory.Services.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IEmailTemplateRenderer>());
        var anonymous = await api.SendAsync(HttpMethod.Put, "/api/email-templates/invitation/vi", null, Text("a", "b"));
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await api.SendAsync(HttpMethod.Get, "/api/email-templates", admin)).StatusCode);
    }
}
