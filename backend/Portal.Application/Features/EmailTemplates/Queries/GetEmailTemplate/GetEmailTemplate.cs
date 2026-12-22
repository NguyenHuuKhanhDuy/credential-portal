using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.EmailTemplates.Queries.GetEmailTemplate;

public record GetEmailTemplateQuery(string Key) : IRequest<BaseResponse<EmailTemplateDetail>>;

public class EmailTemplateLanguageDetail
{
    public string Language { get; set; } = string.Empty;
    public EmailTemplateText Text { get; set; } = new();
    public EmailTemplateText Default { get; set; } = new();
    public bool Customized { get; set; }
    public Dictionary<string, string> Sample { get; set; } = [];
}

public class EmailTemplateDetail
{
    public int Version { get; set; }
    public string? VersionedBy { get; set; }
    public DateTime? VersionedAt { get; set; }
    public string Key { get; set; } = string.Empty;
    public bool Mandatory { get; set; }
    public List<EmailFieldDefinition> Fields { get; set; } = [];
    public List<string> Variables { get; set; } = [];

    /// <summary>Variables the HTML must contain before it can be saved.</summary>
    public List<string> Required { get; set; } = [];

    /// <summary>Variables that may be used as the target of a link; any other link target is rejected.</summary>
    public List<string> Links { get; set; } = [];

    /// <summary>Variables whose value is ready-made HTML, so a preview must not escape them.</summary>
    public List<string> RawVariables { get; set; } = [];
    public List<EmailTemplateLanguageDetail> Languages { get; set; } = [];
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public class GetEmailTemplateHandler(IUnitOfWork uow, IEmailTemplateRenderer renderer, ILogger<GetEmailTemplateHandler> logger) : IRequestHandler<GetEmailTemplateQuery, BaseResponse<EmailTemplateDetail>>
{
    public async Task<BaseResponse<EmailTemplateDetail>> Handle(GetEmailTemplateQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<EmailTemplateDetail>();
        try
        {
            var definition = EmailTemplateCatalog.Find(request.Key);
            var row = await uow.EmailTemplate.GetAll().AsNoTracking().FirstOrDefaultAsync(t => t.Key == request.Key, ct);
            var factory = await uow.EmailTemplateDefault.GetAll().AsNoTracking().FirstOrDefaultAsync(t => t.Key == request.Key, ct);
            if (definition is null || row is null || factory is null)
            {
                response.NotFound(ErrorCode.EMAIL_TEMPLATE_NOT_FOUND);
                return response;
            }

            var detail = new EmailTemplateDetail
            {
                Version = row.Version,
                VersionedBy = row.VersionedBy,
                VersionedAt = row.VersionedAt,
                Key = definition.Key,
                Mandatory = definition.Mandatory,
                Fields = definition.Fields.ToList(),
                Variables = definition.Variables.ToList(),
                Required = definition.Required.ToList(),
                Links = definition.Links.ToList(),
                RawVariables = EmailTemplateCatalog.RawVariables.ToList(),
            };
            foreach (var language in EmailTemplateLanguages.All)
            {
                var preview = await renderer.GetPreviewDataAsync(definition.Key, language, ct);
                var customized = EmailTemplateMapping.IsCustomized(row, factory, language);
                detail.Languages.Add(new EmailTemplateLanguageDetail
                {
                    Language = language,
                    Text = EmailTemplateMapping.TextOf(row, language),
                    Default = EmailTemplateMapping.TextOf(factory, language),
                    Customized = customized,
                    Sample = preview.Sample.ToDictionary(p => p.Key, p => p.Value),
                });
                if (customized)
                {
                    detail.UpdatedAt = row.UpdatedAt;
                    detail.UpdatedBy = row.UpdatedByName;
                }
            }

            response.Ok(detail);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetEmailTemplateHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }

        return response;
    }
}
