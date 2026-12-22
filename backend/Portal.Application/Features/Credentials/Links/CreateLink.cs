using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using BuildingBlocks.Validation;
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

namespace Portal.Application.Features.Credentials.Links;

public record CreateLinkCommand(CredentialLinkKind Kind, CreateLinkBody Link) : IRequest<BaseResponse<CreatedLink>>;

public class CreateLinkValidator : AbstractValidator<CreateLinkCommand>
{
    public CreateLinkValidator()
    {
        var tooLong = ErrorCode.FIELD_TOO_LONG.ToString();
        var required = ErrorCode.FIELD_REQUIRED.ToString();
        RuleFor(x => x.Link).NotNull().WithMessage(required);
        When(x => x.Link is not null, () =>
        {
            RuleFor(x => x.Link.Title).RequiredField().MaximumLength(200).WithMessage(tooLong).OverridePropertyName("title");
            RuleFor(x => x.Link.Message).MaximumLength(2000).WithMessage(tooLong).OverridePropertyName("message");
            RuleFor(x => x.Link.RecipientName).RequiredField().MaximumLength(200).WithMessage(tooLong).OverridePropertyName("recipientName");
            RuleFor(x => x.Link.RecipientEmail).EmailField().OverridePropertyName("recipientEmail");
            RuleFor(x => x.Link.AuthMode).IsInEnum().WithMessage(ErrorCode.FIELD_INVALID.ToString()).OverridePropertyName("authMode");
            RuleFor(x => x.Link.AuthMode).Must((c, v) => c.Kind == CredentialLinkKind.Request || v != CredentialAuthMode.None)
                .WithMessage(ErrorCode.FIELD_INVALID.ToString()).OverridePropertyName("authMode");
            RuleFor(x => x.Link.SaveAsTemplate).MaximumLength(200).WithMessage(tooLong).OverridePropertyName("saveAsTemplate");
            RuleFor(x => x.Link.Notify).NotNull().WithMessage(required).OverridePropertyName("notify");
            RuleFor(x => x.Link.Fields).NotNull().WithMessage(required).OverridePropertyName("fields");
            RuleFor(x => x.Link.Values).NotNull().WithMessage(required).OverridePropertyName("values");
        });
    }
}

public class CreateLinkHandler(
    IUnitOfWork uow,
    ISettingsService settings,
    ICredentialCrypto crypto,
    CredentialContent content,
    CredentialActivity activity,
    CredentialAccess access,
    LinkAddress address,
    ICurrentUser current,
    TimeProvider time,
    ILogger<CreateLinkHandler> logger) : IRequestHandler<CreateLinkCommand, BaseResponse<CreatedLink>>
{
    public async Task<BaseResponse<CreatedLink>> Handle(CreateLinkCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<CreatedLink>();
        try
        {
            if (current.UserId is not { } userId)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var body = request.Link;
            var share = request.Kind == CredentialLinkKind.Share;
            var rules = await settings.GetAsync<CredentialSettings>(SettingsKeys.Credentials, ct);
            var now = time.GetUtcNow().UtcDateTime;
            var expires = DateTime.SpecifyKind(body.ExpiresAt.Kind == DateTimeKind.Local ? body.ExpiresAt.ToUniversalTime() : body.ExpiresAt, DateTimeKind.Utc);

            var specs = FieldRules.Normalize(body.Fields);
            if (share)
            {
                // Everything shared has a value.
                foreach (var spec in specs)
                {
                    spec.Required = true;
                }
            }

            var errors = FieldRules.CheckSpecs(specs, rules);
            // A few minutes of slack: the form computed the time before the request arrived.
            if (expires <= now || expires > now.AddDays(rules.MaxExpiryDays).AddMinutes(5))
            {
                errors.Add(FieldRules.Error("expiresAt", ErrorCode.FIELD_INVALID));
            }
            if (share && (body.MaxViews < 1 || body.MaxViews > rules.MaxViews))
            {
                errors.Add(FieldRules.Error("maxViews", ErrorCode.FIELD_INVALID));
            }
            var values = new Dictionary<string, FieldValue>();
            if (share && errors.Count == 0)
            {
                (values, var valueErrors) = FieldRules.CheckValues(specs, body.Values, rules);
                errors.AddRange(valueErrors);
            }
            if (errors.Count > 0)
            {
                response.BadRequest(ErrorCode.VALIDATION_FAILED).WithValidationErrors(errors);
                return response;
            }

            var id = Guid.NewGuid();
            var nonce = crypto.NewNonce();
            var passcode = body.AuthMode == CredentialAuthMode.Passcode ? crypto.NewPasscode() : null;
            var link = new CredentialLink
            {
                Id = id,
                Kind = request.Kind,
                Title = body.Title.Trim(),
                Message = string.IsNullOrWhiteSpace(body.Message) ? null : body.Message.Trim(),
                RecipientName = body.RecipientName.Trim(),
                RecipientEmail = body.RecipientEmail.Trim(),
                AuthMode = body.AuthMode,
                CreatedById = userId,
                CreatedAt = now,
                ExpiresAt = expires,
                TokenNonce = nonce,
                TokenHash = crypto.Hash(crypto.Token(id, nonce)),
                PasscodeHash = passcode is null ? null : crypto.HashCode(id, passcode),
                MaxViews = share ? body.MaxViews : 1,
                NotifyOpened = !share && body.Notify.Opened,
                NotifySubmitted = !share && body.Notify.Submitted,
                NotifyViewed = share && body.Notify.Viewed,
                NotifyUsedUp = share && body.Notify.UsedUp,
                NotifyLocked = body.Notify.Locked,
            };
            link.Fields = specs.Select((spec, index) => new CredentialField { Id = Guid.NewGuid(), LinkId = id, SortOrder = index, Spec = spec }).ToList();

            await using var transaction = await uow.BeginTransactionAsync(ct);
            uow.CredentialLink.Add(link);
            await uow.SaveChangesAsync(ct);
            foreach (var field in link.Fields)
            {
                if (values.TryGetValue(field.Spec.Key, out var value))
                {
                    await content.StoreAsync(field, value, ct);
                }
            }

            if (body.TemplateId is { } templateId && await uow.CredentialTemplate.GetAll().AnyAsync(t => t.Id == templateId, ct))
            {
                uow.CredentialTemplateUse.Add(new CredentialTemplateUse { Id = Guid.NewGuid(), TemplateId = templateId, UserId = userId, At = now });
            }
            if (!string.IsNullOrWhiteSpace(body.SaveAsTemplate) && await access.HasAnyAsync(userId, ct, Perms.CredentialTemplatesManage))
            {
                uow.CredentialTemplate.Add(new CredentialTemplate
                {
                    Id = Guid.NewGuid(),
                    Name = body.SaveAsTemplate.Trim(),
                    UsedFor = share ? CredentialTemplateUsage.Share : CredentialTemplateUsage.Request,
                    Fields = specs,
                    CreatedAt = now,
                    UpdatedAt = now,
                    UpdatedByName = current.DisplayName,
                });
            }

            activity.Add(link, CredentialEvents.Created, current.DisplayName);
            await uow.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            await activity.AuditAsync(link, AuditAction.Create, "credential_created", ct: ct);

            response.Ok(new CreatedLink { Id = link.Id, Url = address.Of(link), Passcode = passcode, ExpiresAt = link.ExpiresAt });
        }
        catch (Exception ex)
        {
            // A secret already written for a link that was rolled back is left to the vault: nothing points at it.
            ex.LogError(logger, "CreateLinkHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
