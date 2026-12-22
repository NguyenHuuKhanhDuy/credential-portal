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
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Links;

public record ExtendLinkCommand(CredentialLinkKind Kind, Guid Id, DateTime ExpiresAt) : IRequest<BaseResponse>;

public record RevokeLinkCommand(CredentialLinkKind Kind, Guid Id, string? Reason) : IRequest<BaseResponse>;

public record UnlockLinkCommand(CredentialLinkKind Kind, Guid Id, string? Reason) : IRequest<BaseResponse>;

/// <summary>Deletes the data received through a request link before its date.</summary>
public record PurgeLinkCommand(CredentialLinkKind Kind, Guid Id, string Reason) : IRequest<BaseResponse>;

/// <summary>Replaces the passcode; the old one stops working at once, and open visits end.</summary>
public record NewPasscodeCommand(CredentialLinkKind Kind, Guid Id) : IRequest<BaseResponse<CreatedLink>>;

public class RevokeLinkValidator : AbstractValidator<RevokeLinkCommand>
{
    public RevokeLinkValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class UnlockLinkValidator : AbstractValidator<UnlockLinkCommand>
{
    public UnlockLinkValidator()
    {
        RuleFor(x => x.Reason).MaximumLength(500).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

public class PurgeLinkValidator : AbstractValidator<PurgeLinkCommand>
{
    public PurgeLinkValidator()
    {
        RuleFor(x => x.Reason).RequiredField().MaximumLength(500).WithMessage(ErrorCode.FIELD_TOO_LONG.ToString());
    }
}

/// <summary>Finds a link the person may act on: outside the view scope it does not exist, outside the manage scope it is forbidden.</summary>
public class LinkGate(CredentialAccess access, ICurrentUser current, IPermissionService permissions)
{
    public async Task<(CredentialLink? Link, ErrorCode? Error)> FindAsync(CredentialLinkKind kind, Guid id, string permission, CancellationToken ct)
    {
        var visible = await access.QueryAsync(kind, CredentialAccess.ViewPermission(kind), current.UserId, ct);
        var link = await visible.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (link is null)
        {
            return (null, ErrorCode.CRED_LINK_NOT_FOUND);
        }
        if (current.UserId is not { } userId || !await permissions.HasAsync(userId, permission, ct) || !await access.AllowsAsync(link, permission, userId, ct))
        {
            return (null, ErrorCode.FORBIDDEN);
        }
        return (link, null);
    }

    public static void Refuse(BaseResponse response, ErrorCode error)
    {
        if (error == ErrorCode.FORBIDDEN)
        {
            response.Forbidden(error);
        }
        else
        {
            response.NotFound(error);
        }
    }
}

public class ExtendLinkHandler(IUnitOfWork uow, LinkGate gate, ISettingsService settings, CredentialActivity activity, ICurrentUser current, TimeProvider time, ILogger<ExtendLinkHandler> logger)
    : IRequestHandler<ExtendLinkCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(ExtendLinkCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var (link, error) = await gate.FindAsync(request.Kind, request.Id, CredentialAccess.ManagePermission(request.Kind), ct);
            if (link is null)
            {
                LinkGate.Refuse(response, error!.Value);
                return response;
            }

            var now = time.GetUtcNow().UtcDateTime;
            if (!CredentialStatus.IsLive(link, now))
            {
                response.Conflict(ErrorCode.CRED_ACTION_NOT_ALLOWED);
                return response;
            }
            var rules = await settings.GetAsync<CredentialSettings>(SettingsKeys.Credentials, ct);
            var expires = DateTime.SpecifyKind(request.ExpiresAt, DateTimeKind.Utc);
            if (expires <= now || expires > now.AddDays(rules.MaxExpiryDays).AddMinutes(5))
            {
                response.BadRequest(ErrorCode.VALIDATION_FAILED).WithValidationErrors([FieldRules.Error("expiresAt", ErrorCode.FIELD_INVALID)]);
                return response;
            }

            link.ExpiresAt = expires;
            activity.Add(link, CredentialEvents.Extended, current.DisplayName, new Dictionary<string, string> { ["expiresAt"] = expires.ToString("o") });
            await uow.SaveChangesAsync(ct);
            await activity.AuditAsync(link, AuditAction.Update, "credential_extended", ct: ct);
            await activity.ChangedAsync(link);
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ExtendLinkHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class RevokeLinkHandler(IUnitOfWork uow, LinkGate gate, CredentialContent content, CredentialActivity activity, ICurrentUser current, TimeProvider time, ILogger<RevokeLinkHandler> logger)
    : IRequestHandler<RevokeLinkCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(RevokeLinkCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var (link, error) = await gate.FindAsync(request.Kind, request.Id, CredentialAccess.ManagePermission(request.Kind), ct);
            if (link is null)
            {
                LinkGate.Refuse(response, error!.Value);
                return response;
            }

            var now = time.GetUtcNow().UtcDateTime;
            if (!CredentialStatus.IsLive(link, now))
            {
                response.Conflict(ErrorCode.CRED_ACTION_NOT_ALLOWED);
                return response;
            }

            link.RevokedAt = now;
            link.RevokeReason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
            activity.Add(link, CredentialEvents.Revoked, current.DisplayName, Reason(link.RevokeReason));
            await uow.SaveChangesAsync(ct);
            if (link.Kind == CredentialLinkKind.Share)
            {
                await content.DeleteAllAsync(link, ct);
            }
            await activity.AuditAsync(link, AuditAction.Update, "credential_revoked", ct: ct);
            await activity.ChangedAsync(link);
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "RevokeLinkHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    internal static Dictionary<string, string>? Reason(string? reason)
    {
        return reason is null ? null : new Dictionary<string, string> { ["reason"] = reason };
    }
}

public class UnlockLinkHandler(IUnitOfWork uow, LinkGate gate, CredentialActivity activity, ICurrentUser current, TimeProvider time, ILogger<UnlockLinkHandler> logger)
    : IRequestHandler<UnlockLinkCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UnlockLinkCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var (link, error) = await gate.FindAsync(request.Kind, request.Id, CredentialAccess.ManagePermission(request.Kind), ct);
            if (link is null)
            {
                LinkGate.Refuse(response, error!.Value);
                return response;
            }
            if (CredentialStatus.Of(link, time.GetUtcNow().UtcDateTime) != CredentialStatus.Locked)
            {
                response.Conflict(ErrorCode.CRED_ACTION_NOT_ALLOWED);
                return response;
            }

            link.LockedAt = null;
            link.FailedAttempts = 0;
            link.OtpSendCount = 0;
            activity.Add(link, CredentialEvents.Unlocked, current.DisplayName, RevokeLinkHandler.Reason(request.Reason?.Trim()));
            await uow.SaveChangesAsync(ct);
            await activity.AuditAsync(link, AuditAction.Security, "credential_unlocked", ct: ct);
            await activity.ChangedAsync(link);
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "UnlockLinkHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class PurgeLinkHandler(IUnitOfWork uow, LinkGate gate, CredentialContent content, CredentialActivity activity, ICurrentUser current, ILogger<PurgeLinkHandler> logger)
    : IRequestHandler<PurgeLinkCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(PurgeLinkCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var (link, error) = await gate.FindAsync(request.Kind, request.Id, CredentialAccess.ManagePermission(request.Kind), ct);
            if (link is null)
            {
                LinkGate.Refuse(response, error!.Value);
                return response;
            }
            if (link.Kind != CredentialLinkKind.Request || link.SubmittedAt is null || link.ContentDeletedAt is not null)
            {
                response.Conflict(ErrorCode.CRED_ACTION_NOT_ALLOWED);
                return response;
            }

            activity.Add(link, CredentialEvents.Purged, current.DisplayName, RevokeLinkHandler.Reason(request.Reason.Trim()));
            await content.DeleteAllAsync(link, ct);
            await uow.SaveChangesAsync(ct);
            await activity.AuditAsync(link, AuditAction.Delete, "credential_data_deleted", ct: ct);
            await activity.ChangedAsync(link);
            response.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "PurgeLinkHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class NewPasscodeHandler(IUnitOfWork uow, LinkGate gate, ICredentialCrypto crypto, CredentialActivity activity, LinkAddress address, ICurrentUser current, TimeProvider time, ILogger<NewPasscodeHandler> logger)
    : IRequestHandler<NewPasscodeCommand, BaseResponse<CreatedLink>>
{
    public async Task<BaseResponse<CreatedLink>> Handle(NewPasscodeCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<CreatedLink>();
        try
        {
            var (link, error) = await gate.FindAsync(request.Kind, request.Id, CredentialAccess.ManagePermission(request.Kind), ct);
            if (link is null)
            {
                LinkGate.Refuse(response, error!.Value);
                return response;
            }
            if (link.AuthMode != CredentialAuthMode.Passcode || !CredentialStatus.IsLive(link, time.GetUtcNow().UtcDateTime))
            {
                response.Conflict(ErrorCode.CRED_ACTION_NOT_ALLOWED);
                return response;
            }

            var passcode = crypto.NewPasscode();
            link.PasscodeHash = crypto.HashCode(link.Id, passcode);
            // Whoever is on the page got there with the old passcode, which may be the reason for replacing it.
            var visits = await uow.CredentialSession.GetAll().Where(s => s.LinkId == link.Id && s.EndedAt == null).ToListAsync(ct);
            foreach (var visit in visits)
            {
                visit.EndedAt = time.GetUtcNow().UtcDateTime;
            }
            activity.Add(link, CredentialEvents.NewPasscode, current.DisplayName);
            await uow.SaveChangesAsync(ct);
            await activity.AuditAsync(link, AuditAction.Security, "credential_new_passcode", ct: ct);
            await activity.ChangedAsync(link);
            response.Ok(new CreatedLink { Id = link.Id, Url = address.Of(link), Passcode = passcode, ExpiresAt = link.ExpiresAt });
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "NewPasscodeHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
