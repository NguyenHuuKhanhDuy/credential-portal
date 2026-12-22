using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.EmailTemplates.Queries.ListEmailTemplates;

public record ListEmailTemplatesQuery : IRequest<BaseResponse<List<EmailTemplateListItem>>>;

public class EmailTemplateListItem
{
    public string Key { get; set; } = string.Empty;
    public bool Mandatory { get; set; }

    /// <summary>Languages whose text differs from the factory text.</summary>
    public List<string> CustomizedLanguages { get; set; } = [];

    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public class ListEmailTemplatesHandler(IUnitOfWork uow, ILogger<ListEmailTemplatesHandler> logger) : IRequestHandler<ListEmailTemplatesQuery, BaseResponse<List<EmailTemplateListItem>>>
{
    public async Task<BaseResponse<List<EmailTemplateListItem>>> Handle(ListEmailTemplatesQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<List<EmailTemplateListItem>>();
        try
        {
            var rows = await uow.EmailTemplate.GetAll().AsNoTracking().ToListAsync(ct);
            var factory = await uow.EmailTemplateDefault.GetAll().AsNoTracking().ToListAsync(ct);
            var items = new List<EmailTemplateListItem>();
            foreach (var definition in EmailTemplateCatalog.All)
            {
                var row = rows.FirstOrDefault(r => r.Key == definition.Key);
                var original = factory.FirstOrDefault(r => r.Key == definition.Key);
                var item = new EmailTemplateListItem { Key = definition.Key, Mandatory = definition.Mandatory };
                if (row is not null && original is not null)
                {
                    item.CustomizedLanguages = EmailTemplateLanguages.All.Where(l => EmailTemplateMapping.IsCustomized(row, original, l)).ToList();
                    if (item.CustomizedLanguages.Count > 0)
                    {
                        item.UpdatedAt = row.UpdatedAt;
                        item.UpdatedBy = row.UpdatedByName;
                    }
                }

                items.Add(item);
            }

            response.Ok(items);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ListEmailTemplatesHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }

        return response;
    }
}
