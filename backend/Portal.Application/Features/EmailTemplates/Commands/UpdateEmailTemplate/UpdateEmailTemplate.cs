using Portal.Application.Common;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.EmailTemplates.Commands.UpdateEmailTemplate;

public record UpdateEmailTemplateCommand(string Key, string Language, EmailTemplateText Text, int? Version = null) : IRequest<BaseResponse<List<EmailTemplateIssue>>>;

/// <summary>On a validation failure the response is a 400 whose data lists the offending fields, so the form can mark them.</summary>
public class UpdateEmailTemplateHandler(IUnitOfWork uow, IEmailTemplateRenderer renderer, ICurrentUser current, IAuditWriter audit, ILogger<UpdateEmailTemplateHandler> logger, TimeProvider time) : IRequestHandler<UpdateEmailTemplateCommand, BaseResponse<List<EmailTemplateIssue>>>
{
    public async Task<BaseResponse<List<EmailTemplateIssue>>> Handle(UpdateEmailTemplateCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<List<EmailTemplateIssue>>();
        try
        {
            var row = await uow.EmailTemplate.GetAll().FirstOrDefaultAsync(t => t.Key == request.Key, ct);
            if (row is null || !EmailTemplateLanguages.IsSupported(request.Language))
            {
                response.NotFound(ErrorCode.EMAIL_TEMPLATE_NOT_FOUND);
                return response;
            }

            var definition = EmailTemplateCatalog.Find(request.Key);
            if (definition is null)
            {
                response.NotFound(ErrorCode.EMAIL_TEMPLATE_NOT_FOUND);
                return response;
            }

            var issues = renderer.Validate(request.Key, request.Text);
            if (issues.Count > 0)
            {
                response.BadRequest(ErrorCode.EMAIL_TEMPLATE_INVALID);
                response.Data = issues.ToList();
                return response;
            }

            RecordVersion.Ensure(row, request.Version);
            var before = EmailTemplateMapping.TextOf(row, request.Language);
            EmailTemplateMapping.Apply(row, definition, request.Language, request.Text);
            row.UpdatedAt = time.GetUtcNow().UtcDateTime;
            row.UpdatedBy = current.UserId;
            row.UpdatedByName = current.DisplayName;
            await uow.SaveChangesAsync(ct);
            var changes = EmailTemplateMapping.Diff(request.Language, before, EmailTemplateMapping.TextOf(row, request.Language));
            if (changes.Count > 0)
            {
                await audit.WriteAsync(AuditAction.Update, "EmailTemplate", request.Key, "email_template_updated", changes, ct: ct);
            }

            response.Ok(new List<EmailTemplateIssue>());
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "UpdateEmailTemplateHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }

        return response;
    }
}
