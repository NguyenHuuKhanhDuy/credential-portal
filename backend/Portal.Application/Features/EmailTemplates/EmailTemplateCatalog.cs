using Portal.Application.Common.Interfaces;

namespace Portal.Application.Features.EmailTemplates;

/// <summary>One editable field of a template. Limit is a character cap (null for none); Multiline fields get the code editor or a text area.</summary>
public record EmailFieldDefinition(string Name, int? Limit, bool Required, bool Multiline);

/// <summary>
/// Variables is every name a template may use. Required must all appear in the HTML. Links are the variables that may
/// be used as a link target; a template without any cannot contain links at all.
/// </summary>
public record EmailTemplateDefinition(
    string Key,
    EmailKind Kind,
    bool Mandatory,
    IReadOnlyList<string> Variables,
    IReadOnlyList<string> Required,
    IReadOnlyList<string> Links)
{
    /// <summary>Variables that may only be used in the HTML, never in the subject or preheader.</summary>
    public IReadOnlyList<string> BodyOnly { get; init; } = [];

    public IReadOnlyList<EmailFieldDefinition> Fields
    {
        get
        {
            return EmailTemplateCatalog.Fields;
        }
    }

    public string? LinkVariable
    {
        get
        {
            return Links.FirstOrDefault();
        }
    }
}

public static class EmailFields
{
    public const string Subject = "subject";
    public const string Preheader = "preheader";
    public const string Html = "html";
}

public static class EmailHtmlLimits
{
    public const int MaxBytes = 100 * 1024;
}

/// <summary>The words of one template in one language, by field name.</summary>
public class EmailTemplateText
{
    public Dictionary<string, string> Fields { get; set; } = [];

    public string Get(string field)
    {
        if (Fields.TryGetValue(field, out var value))
        {
            return value;
        }

        return string.Empty;
    }
}

/// <summary>A problem found in one field. Variable is the offending name, Suggestion the closest valid one, Line the 1-based line inside the HTML.</summary>
public record EmailTemplateIssue(string Field, string Code, string? Variable, string? Suggestion, int? Line = null);

public record EmailFact(string Label, string Value);

public record EmailSystemParts(string CompanyName, string FallbackLine, string Note, string Footer, IReadOnlyList<EmailFact> Facts);

public record EmailPreviewData(IReadOnlyDictionary<string, string> Sample);

/// <summary>
/// The fixed templates. Which variables each one accepts and which of them are required depend on what the
/// sending code knows, so they are code decisions; the HTML, subject and preheader live in the database.
/// </summary>
public static class EmailTemplateCatalog
{
    public const string Notification = "notification";
    public const string LogoVariable = "logo_cong_ty";

    /// <summary>Variables whose value is ready-made HTML (the others are plain text and get escaped).</summary>
    public static readonly IReadOnlyList<string> RawVariables = [LogoVariable];

    public static readonly IReadOnlyList<EmailFieldDefinition> Fields =
    [
        new(EmailFields.Subject, 60, true, false),
        new(EmailFields.Preheader, 90, false, false),
        new(EmailFields.Html, null, true, true),
    ];

    public static readonly IReadOnlyList<EmailTemplateDefinition> All =
    [
        new("invitation", EmailKind.Invitation, true,
            ["ten_nguoi_nhan", "nguoi_moi", "vai_tro", "phong_ban", "ten_cong_ty", "logo_cong_ty", "link_nhan_loi_moi", "han_loi_moi"],
            ["link_nhan_loi_moi", "han_loi_moi"], ["link_nhan_loi_moi"]),
        new("password_reset", EmailKind.PasswordReset, true,
            ["ten_nguoi_nhan", "email", "ten_cong_ty", "logo_cong_ty", "link_dat_lai_mat_khau", "han_lien_ket"],
            ["link_dat_lai_mat_khau", "han_lien_ket"], ["link_dat_lai_mat_khau"]),
        new("email_change", EmailKind.EmailChange, true,
            ["ten_nguoi_nhan", "email_moi", "email_cu", "ten_cong_ty", "logo_cong_ty", "link_xac_nhan_email", "han_lien_ket"],
            ["link_xac_nhan_email", "han_lien_ket"], ["link_xac_nhan_email"]),
        new("email_change_notice", EmailKind.EmailChangeNotice, true,
            ["ten_nguoi_nhan", "email_moi", "nguoi_doi", "thoi_diem", "ten_cong_ty", "logo_cong_ty"], [], []),
        new("two_factor_reset", EmailKind.TwoFactorReset, true,
            ["ten_nguoi_nhan", "nguoi_dat_lai", "ten_cong_ty", "logo_cong_ty", "link_dang_nhap"],
            ["link_dang_nhap"], ["link_dang_nhap"]),
        new("new_device", EmailKind.NewDevice, true,
            ["ten_nguoi_nhan", "thiet_bi", "vi_tri", "thoi_diem", "dia_chi_ip", "ten_cong_ty", "logo_cong_ty", "link_thiet_bi"],
            ["link_thiet_bi"], ["link_thiet_bi"]),
        new("account_locked", EmailKind.AccountLocked, true,
            ["ten_nguoi_nhan", "email", "thoi_diem", "ten_cong_ty", "logo_cong_ty"], [], []),
        new("export_ready", EmailKind.ExportReady, false,
            ["ten_nguoi_nhan", "ten_file_xuat", "thoi_diem_yeu_cau", "so_dong", "bo_loc", "dinh_dang", "ten_cong_ty", "logo_cong_ty", "link_tai_file"],
            ["link_tai_file"], ["link_tai_file"]),
        new("credential_code", EmailKind.CredentialCode, true,
            ["ten_link", "nguoi_gui", "ma_xac_nhan", "han_ma", "so_phut", "ten_cong_ty", "logo_cong_ty"],
            ["ma_xac_nhan", "han_ma"], [])
        {
            // A code must not show in the inbox list or on a lock screen.
            BodyOnly = ["ma_xac_nhan"],
        },
        new("maintenance", EmailKind.Maintenance, false,
            ["ten_nguoi_nhan", "bat_dau", "du_kien_xong", "pham_vi", "ten_cong_ty", "logo_cong_ty"], [], []),
    ];

    public static EmailTemplateDefinition? Find(string key)
    {
        return All.FirstOrDefault(t => t.Key == key);
    }

    public static EmailTemplateDefinition? Find(EmailKind kind)
    {
        return All.FirstOrDefault(t => t.Kind == kind);
    }
}
