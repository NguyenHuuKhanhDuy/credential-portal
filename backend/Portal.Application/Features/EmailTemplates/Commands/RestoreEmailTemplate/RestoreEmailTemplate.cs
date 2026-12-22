using Portal.Application.Common;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.EmailTemplates.Commands.RestoreEmailTemplate;

/// <summary>Puts the factory text back for the given languages only.</summary>
public record RestoreEmailTemplateCommand(string Key, List<string> Languages, int? Version = null) : IRequest<BaseResponse>;

public class RestoreEmailTemplateHandler(IUnitOfWork uow, ICurrentUser current, IAuditWriter audit, ILogger<RestoreEmailTemplateHandler> logger, TimeProvider time) : IRequestHandler<RestoreEmailTemplateCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(RestoreEmailTemplateCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var row = await uow.EmailTemplate.GetAll().FirstOrDefaultAsync(t => t.Key == request.Key, ct);
            var factory = await uow.EmailTemplateDefault.GetAll().AsNoTracking().FirstOrDefaultAsync(t => t.Key == request.Key, ct);
            var definition = EmailTemplateCatalog.Find(request.Key);
            if (row is null || factory is null || definition is null)
            {
                response.NotFound(ErrorCode.EMAIL_TEMPLATE_NOT_FOUND);
                return response;
            }

            RecordVersion.Ensure(row, request.Version);
            var languages = request.Languages.Distinct().Where(EmailTemplateLanguages.IsSupported).ToList();
            var targets = languages.Where(l => EmailTemplateMapping.IsCustomized(row, factory, l)).ToList();
            if (targets.Count == 0)
            {
                response.BadRequest(ErrorCode.EMAIL_TEMPLATE_NOT_CUSTOMIZED);
                return response;
            }

            var changes = new List<object>();
            foreach (var language in targets)
            {
                var original = EmailTemplateMapping.TextOf(factory, language);
                changes.AddRange(EmailTemplateMapping.Diff(language, EmailTemplateMapping.TextOf(row, language), original));
                EmailTemplateMapping.Apply(row, definition, language, original);
            }

            row.UpdatedAt = time.GetUtcNow().UtcDateTime;
            row.UpdatedBy = current.UserId;
            row.UpdatedByName = current.DisplayName;
            await uow.SaveChangesAsync(ct);
            await audit.WriteAsync(AuditAction.Update, "EmailTemplate", request.Key, "email_template_restored", changes, ct: ct);
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "RestoreEmailTemplateHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }

        return response;
    }
}
