using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.EmailTemplates;
using Portal.Application.Permissions;
using Portal.Infrastructure.Persistence;

namespace Portal.UnitTests.Integration;

/// <summary>The catalog lives in the database and is filled by migrations; these checks catch a code constant with no row behind it.</summary>
[Collection("api")]
public class CatalogDataTests(ApiFactory factory)
{
    [Fact]
    public async Task EveryPermsConstant_HasARowInTheDatabase_AndInTheLoadedCatalog()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var catalog = scope.ServiceProvider.GetRequiredService<PermissionCatalog>();
        var codes = await db.Permissions.Select(p => p.Code).ToListAsync();
        foreach (var field in typeof(Perms).GetFields().Where(f => f.IsLiteral))
        {
            var code = (string)field.GetRawConstantValue()!;
            Assert.Contains(code, codes);
            Assert.True(catalog.Contains(code), $"{field.Name} missing from the loaded catalog");
        }
    }

    [Fact]
    public async Task SensitiveAndIrreversibleFlags_FollowTheDesign()
    {
        using var scope = factory.Services.CreateScope();
        var catalog = scope.ServiceProvider.GetRequiredService<PermissionCatalog>();
        Assert.True(catalog.Find(Perms.UsersAssignRole)!.Sensitive);
        Assert.True(catalog.Find(Perms.UsersLock)!.Sensitive);
        Assert.True(catalog.Find(Perms.UsersDelete)!.Irreversible);
        Assert.True(catalog.Find(Perms.UsersView)!.SupportsScope);
        Assert.Equal("core", catalog.Groups.First(g => g.Key == "admin").Tag);
        Assert.Equal(8, catalog.Groups.First(g => g.Key == "credentials").Permissions.Count);
        Assert.DoesNotContain(catalog.Groups, g => g.Key == "leave");
        await Task.CompletedTask;
    }

    [Fact]
    public async Task EveryPermissionMenuAndGroup_HasText_AndPointsAtExistingRows()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var menus = await db.Menus.ToListAsync();
        var groups = await db.PermissionGroups.ToListAsync();
        foreach (var permission in await db.Permissions.ToListAsync())
        {
            Assert.Contains(menus, m => m.Key == permission.MenuKey);
            Assert.Contains(groups, g => g.Key == permission.GroupKey);
            Assert.True(permission.Title.Values.ContainsKey("vi") && permission.Title.Values.ContainsKey("en"), permission.Code);
            Assert.True(permission.Description.Values.ContainsKey("vi") && permission.Description.Values.ContainsKey("en"), permission.Code);
        }
        foreach (var menu in menus)
        {
            Assert.True(menu.Title.Values.ContainsKey("vi") && menu.Title.Values.ContainsKey("en"), menu.Key);
        }
        Assert.All(menus.Where(m => m.ParentId != null), m => Assert.Contains(menus, p => p.Id == m.ParentId));
        Assert.NotEmpty(await db.SearchActions.ToListAsync());
        Assert.Equal(11, await db.NotificationTemplates.CountAsync());
    }

    [Fact]
    public async Task EveryTemplate_RendersInBothLanguages_WithEveryPlaceholderFilled()
    {
        using var scope = factory.Services.CreateScope();
        var renderer = scope.ServiceProvider.GetRequiredService<IEmailTemplateRenderer>();
        foreach (var definition in EmailTemplateCatalog.All)
        {
            var data = definition.Variables.ToDictionary(v => v, v => v == "ten_nguoi_nhan" ? "A <b>Name</b>" : "value-" + v);
            data["link"] = "https://portal.test/go?x=1&y=2";
            foreach (var language in new[] { "vi", "en" })
            {
                var mail = await renderer.RenderAsync(definition.Kind, language, data);
                Assert.False(string.IsNullOrWhiteSpace(mail.Subject), $"{definition.Key}/{language} subject");
                Assert.DoesNotContain("{{", mail.Subject + mail.HtmlBody + mail.TextBody);
                Assert.DoesNotContain("<b>Name</b>", mail.HtmlBody);
                // The verification code is sent to someone outside the company, greeted without a name.
                if (definition.Variables.Contains("ten_nguoi_nhan"))
                {
                    Assert.Contains("&lt;b&gt;Name&lt;/b&gt;", mail.HtmlBody);
                    Assert.Contains("A <b>Name</b>", mail.TextBody);
                }
                if (definition.LinkVariable is not null)
                {
                    Assert.Contains("href=\"https://portal.test/go?x=1&amp;y=2\"", mail.HtmlBody);
                    Assert.Contains("https://portal.test/go?x=1&y=2", mail.TextBody);
                }
            }
        }
    }

    [Fact]
    public async Task EveryTemplate_HasDefaultsAndLabels_ForBothLanguages()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var defaults = await db.EmailTemplateDefaults.ToListAsync();
        var rows = await db.EmailTemplates.ToListAsync();
        foreach (var definition in EmailTemplateCatalog.All)
        {
            var factoryRow = Assert.Single(defaults, d => d.Key == definition.Key);
            Assert.Contains(rows, r => r.Key == definition.Key);
            foreach (var language in new[] { "vi", "en" })
            {
                var text = EmailTemplateMapping.TextOf(factoryRow, language);
                Assert.False(string.IsNullOrWhiteSpace(text.Get("subject")), $"{definition.Key}/{language}");
                Assert.False(string.IsNullOrWhiteSpace(text.Get("html")), $"{definition.Key}/{language}");
                var found = scope.ServiceProvider.GetRequiredService<IEmailTemplateRenderer>().Validate(definition.Key, text);
                Assert.True(found.Count == 0, definition.Key + "/" + language + ": " + string.Join("; ", found));
            }
        }
    }
}
