using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Credentials.Services;
using Portal.Application.Features.Settings;
using Portal.Application.Permissions;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Templates;

public class TemplateDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public CredentialTemplateUsage UsedFor { get; set; }
    public List<CredentialFieldSpec> Fields { get; set; } = [];
    public int Uses { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }

    /// <summary>When the signed-in person last used it.</summary>
    public DateTime? RecentlyUsedAt { get; set; }
}

public class TemplateBody
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public CredentialTemplateUsage UsedFor { get; set; } = CredentialTemplateUsage.Both;
    public List<CredentialFieldSpec> Fields { get; set; } = [];
}

public record ListTemplatesQuery : IRequest<BaseResponse<List<TemplateDto>>>;

public record GetTemplateQuery(Guid Id) : IRequest<BaseResponse<TemplateDto>>;

/// <summary>Creates a template when Id is null, otherwise replaces it.</summary>
public record SaveTemplateCommand(Guid? Id, TemplateBody Template) : IRequest<BaseResponse<TemplateDto>>;

public record DeleteTemplateCommand(Guid Id) : IRequest<BaseResponse>;

public class SaveTemplateValidator : AbstractValidator<SaveTemplateCommand>
{
    public SaveTemplateValidator()
    {
        RuleFor(x => x.Template).NotNull().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        When(x => x.Template is not null, () =>
        {
            RuleFor(x => x.Template.Name).RequiredField().MaximumLength(200).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString()).OverridePropertyName("name");
            RuleFor(x => x.Template.Description).MaximumLength(500).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString()).OverridePropertyName("description");
            RuleFor(x => x.Template.UsedFor).IsInEnum().WithMessage(ErrorCode.FIELD_INVALID.ToString()).OverridePropertyName("usedFor");
            RuleFor(x => x.Template.Fields).NotNull().WithMessage(ErrorCode.FIELD_REQUIRED.ToString()).OverridePropertyName("fields");
        });
    }
}

public class ListTemplatesHandler(IUnitOfWork uow, CredentialAccess access, ICurrentUser current, ILogger<ListTemplatesHandler> logger)
    : IRequestHandler<ListTemplatesQuery, BaseResponse<List<TemplateDto>>>
{
    public async Task<BaseResponse<List<TemplateDto>>> Handle(ListTemplatesQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<List<TemplateDto>>();
        try
        {
            if (!await TemplateMapping.CanReadAsync(access, current, ct))
            {
                response.Forbidden(ErrorCode.FORBIDDEN);
                return response;
            }
            var templates = await uow.CredentialTemplate.GetAll().AsNoTracking().OrderBy(t => t.Name).ToListAsync(ct);
            response.Ok(await TemplateMapping.ToDtoAsync(uow, templates, current.UserId, ct));
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ListTemplatesHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class GetTemplateHandler(IUnitOfWork uow, CredentialAccess access, ICurrentUser current, ILogger<GetTemplateHandler> logger)
    : IRequestHandler<GetTemplateQuery, BaseResponse<TemplateDto>>
{
    public async Task<BaseResponse<TemplateDto>> Handle(GetTemplateQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<TemplateDto>();
        try
        {
            if (!await TemplateMapping.CanReadAsync(access, current, ct))
            {
                response.Forbidden(ErrorCode.FORBIDDEN);
                return response;
            }
            var template = await uow.CredentialTemplate.GetAll().AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.Id, ct);
            if (template is null)
            {
                response.NotFound(ErrorCode.CRED_TEMPLATE_NOT_FOUND);
                return response;
            }
            response.Ok((await TemplateMapping.ToDtoAsync(uow, [template], current.UserId, ct))[0]);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetTemplateHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class SaveTemplateHandler(IUnitOfWork uow, ISettingsService settings, ICurrentUser current, TimeProvider time, ILogger<SaveTemplateHandler> logger)
    : IRequestHandler<SaveTemplateCommand, BaseResponse<TemplateDto>>
{
    public async Task<BaseResponse<TemplateDto>> Handle(SaveTemplateCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<TemplateDto>();
        try
        {
            var body = request.Template;
            var rules = await settings.GetAsync<CredentialSettings>(SettingsKeys.Credentials, ct);
            var fields = FieldRules.Normalize(body.Fields);
            var errors = FieldRules.CheckSpecs(fields, rules);
            if (errors.Count > 0)
            {
                response.BadRequest(ErrorCode.VALIDATION_FAILED).WithValidationErrors(errors);
                return response;
            }

            var now = time.GetUtcNow().UtcDateTime;
            CredentialTemplate? template;
            if (request.Id is { } id)
            {
                template = await uow.CredentialTemplate.GetAll().FirstOrDefaultAsync(t => t.Id == id, ct);
                if (template is null)
                {
                    response.NotFound(ErrorCode.CRED_TEMPLATE_NOT_FOUND);
                    return response;
                }
            }
            else
            {
                template = new CredentialTemplate { Id = Guid.NewGuid(), CreatedAt = now };
                uow.CredentialTemplate.Add(template);
            }

            template.Name = body.Name.Trim();
            template.Description = string.IsNullOrWhiteSpace(body.Description) ? null : body.Description.Trim();
            template.UsedFor = body.UsedFor;
            template.Fields = fields;
            template.UpdatedAt = now;
            template.UpdatedByName = current.DisplayName;
            await uow.SaveChangesAsync(ct);
            response.Ok((await TemplateMapping.ToDtoAsync(uow, [template], current.UserId, ct))[0]);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "SaveTemplateHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class DeleteTemplateHandler(IUnitOfWork uow, IAuditWriter audit, ILogger<DeleteTemplateHandler> logger) : IRequestHandler<DeleteTemplateCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(DeleteTemplateCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var template = await uow.CredentialTemplate.GetAll().FirstOrDefaultAsync(t => t.Id == request.Id, ct);
            if (template is null)
            {
                response.NotFound(ErrorCode.CRED_TEMPLATE_NOT_FOUND);
                return response;
            }
            uow.CredentialTemplate.Remove(template);
            await uow.SaveChangesAsync(ct);
            await audit.WriteAsync(AuditAction.Delete, "CredentialTemplate", template.Id.ToString(), "credential_template_deleted", ct: ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "DeleteTemplateHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

internal static class TemplateMapping
{
    public static async Task<bool> CanReadAsync(CredentialAccess access, ICurrentUser current, CancellationToken ct)
    {
        return await access.HasAnyAsync(current.UserId, ct, Perms.CredentialRequestsView, Perms.CredentialSharesView, Perms.CredentialTemplatesManage);
    }

    public static async Task<List<TemplateDto>> ToDtoAsync(IUnitOfWork uow, IReadOnlyList<CredentialTemplate> templates, Guid? userId, CancellationToken ct)
    {
        var ids = templates.Select(t => t.Id).ToList();
        var uses = await uow.CredentialTemplateUse.GetAll().AsNoTracking()
            .Where(u => ids.Contains(u.TemplateId))
            .GroupBy(u => u.TemplateId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);
        var recent = await uow.CredentialTemplateUse.GetAll().AsNoTracking()
            .Where(u => ids.Contains(u.TemplateId) && u.UserId == userId)
            .GroupBy(u => u.TemplateId)
            .Select(g => new { g.Key, At = g.Max(u => u.At) })
            .ToDictionaryAsync(x => x.Key, x => x.At, ct);

        return templates.Select(t => new TemplateDto
        {
            Id = t.Id,
            Name = t.Name,
            Description = t.Description,
            UsedFor = t.UsedFor,
            Fields = t.Fields,
            Uses = uses.GetValueOrDefault(t.Id),
            UpdatedAt = t.UpdatedAt,
            UpdatedByName = t.UpdatedByName,
            RecentlyUsedAt = recent.TryGetValue(t.Id, out var at) ? at : null,
        }).ToList();
    }
}
