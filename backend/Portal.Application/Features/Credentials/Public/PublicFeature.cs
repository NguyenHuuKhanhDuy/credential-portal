using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Credentials.Services;
using Portal.Application.Features.Notifications;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Public;

public record OpenLinkCommand(string? Token) : IRequest<BaseResponse<PublicLink>>;

public record SendCodeCommand(string? Token, string Language) : IRequest<BaseResponse<CodeSent>>;

public record VerifyCodeCommand(string? Token, string? Code) : IRequest<BaseResponse<VerifyResult>>;

public record SubmitValuesCommand(string? Token, string? SessionToken, List<FieldInput> Values) : IRequest<BaseResponse<SubmitReceipt>>;

public record DownloadSharedFileCommand(string? Token, string? SessionToken, Guid FieldId) : IRequest<BaseResponse<PublicFile>>;

/// <summary>The partner leaves the page.</summary>
public record LeaveLinkCommand(string? Token, string? SessionToken) : IRequest<BaseResponse>;

public class OpenLinkHandler(IUnitOfWork uow, PublicLinkService links, CredentialActivity activity, ILogger<OpenLinkHandler> logger)
    : IRequestHandler<OpenLinkCommand, BaseResponse<PublicLink>>
{
    public async Task<BaseResponse<PublicLink>> Handle(OpenLinkCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<PublicLink>();
        try
        {
            var company = await links.CompanyAsync(ct);
            var result = new PublicLink { CompanyName = company.Name, TimeZone = company.TimeZone };
            var link = await links.FindLiveAsync(request.Token, ct);
            // Unknown, expired, revoked, used up and already sent all look the same.
            if (link is null)
            {
                response.Ok(result);
                return response;
            }
            if (link.LockedAt is not null)
            {
                result.State = PublicStates.Locked;
                result.LockAfter = (await links.RulesAsync(ct)).LockAfter;
                response.Ok(result);
                return response;
            }

            result.State = PublicStates.Ready;
            result.Kind = link.Kind;
            result.AuthMode = link.AuthMode;
            result.CreatorName = link.CreatedBy?.FullName;
            result.CreatorDepartment = link.CreatedBy?.Department?.Name;
            result.Title = link.Title;
            result.Message = link.Message;
            result.RecipientName = link.RecipientName;
            result.ExpiresAt = link.ExpiresAt;
            result.FieldCount = await uow.CredentialField.GetAll().CountAsync(f => f.LinkId == link.Id, ct);
            result.ViewsLeft = link.MaxViews - link.ViewsUsed;
            result.LockAfter = (await links.RulesAsync(ct)).LockAfter;
            if (link.AuthMode == CredentialAuthMode.Otp)
            {
                result.MaskedEmail = PublicLinkService.MaskEmail(link.RecipientEmail);
            }

            var first = false;
            if (link.FirstOpenedAt is null)
            {
                // Written on its own, so of two opens at the same moment one wins and neither leaves the link stale.
                var openedAt = links.Now;
                var rows = await uow.CredentialLink.GetAll()
                    .Where(l => l.Id == link.Id && l.FirstOpenedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.FirstOpenedAt, openedAt), ct);
                first = rows == 1;
            }
            activity.Add(link, CredentialEvents.Opened, args: first ? new Dictionary<string, string> { ["first"] = "true" } : null);
            await uow.SaveChangesAsync(ct);
            if (first && link.NotifyOpened)
            {
                await activity.NotifyOwnerAsync(link, NotificationTypes.CredentialOpened, ct);
            }
            if (first)
            {
                await activity.ChangedAsync(link);
            }

            if (link.AuthMode == CredentialAuthMode.None)
            {
                result.Visit = await links.StartVisitAsync(link, ct);
            }
            response.Ok(result);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "OpenLinkHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class SendCodeHandler(
    IUnitOfWork uow,
    PublicLinkService links,
    ICredentialCrypto crypto,
    IEmailSender email,
    CredentialActivity activity,
    ISettingsService settings,
    ILogger<SendCodeHandler> logger) : IRequestHandler<SendCodeCommand, BaseResponse<CodeSent>>
{
    public async Task<BaseResponse<CodeSent>> Handle(SendCodeCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<CodeSent>();
        try
        {
            var link = await links.FindLiveAsync(request.Token, ct);
            if (link is null || link.AuthMode != CredentialAuthMode.Otp)
            {
                response.NotFound(ErrorCode.CRED_LINK_UNAVAILABLE);
                return response;
            }
            if (link.LockedAt is not null)
            {
                response.Locked(ErrorCode.CRED_LINK_LOCKED);
                return response;
            }

            var now = links.Now;
            var previous = await uow.CredentialOtp.GetAll().Where(o => o.LinkId == link.Id).OrderByDescending(o => o.SentAt).FirstOrDefaultAsync(ct);
            if (previous is not null && previous.SentAt.AddSeconds(CredentialLimits.ResendAfterSeconds) > now)
            {
                response.TooManyRequest(code: ErrorCode.CRED_CODE_WAIT);
                return response;
            }
            if (link.OtpSendCount >= CredentialLimits.MaxCodesSent)
            {
                response.TooManyRequest(code: ErrorCode.CRED_CODE_LIMIT);
                return response;
            }

            var rules = await links.RulesAsync(ct);
            var code = crypto.NewOneTimeCode();
            var expires = now.AddMinutes(rules.CodeMinutes);
            var otp = new CredentialOtp { Id = Guid.NewGuid(), LinkId = link.Id, CodeHash = crypto.HashCode(link.Id, code), SentAt = now, ExpiresAt = expires };

            // Only the newest code works.
            var open = await uow.CredentialOtp.GetAll().Where(o => o.LinkId == link.Id && o.UsedAt == null).ToListAsync(ct);
            foreach (var old in open)
            {
                old.UsedAt = now;
            }
            uow.CredentialOtp.Add(otp);
            link.OtpSendCount++;
            activity.Add(link, previous is null ? CredentialEvents.CodeSent : CredentialEvents.CodeResent, args: new Dictionary<string, string> { ["email"] = PublicLinkService.MaskEmail(link.RecipientEmail) });
            // Saved before sending: two requests at once must not both send.
            await uow.SaveChangesAsync(ct);

            var data = new Dictionary<string, string>
            {
                ["ten_link"] = link.Title,
                ["nguoi_gui"] = link.CreatedBy?.FullName ?? string.Empty,
                ["ma_xac_nhan"] = $"{code[..3]} {code[3..]}",
                ["han_ma"] = await CompanyTimeAsync(expires, ct),
                ["so_phut"] = rules.CodeMinutes.ToString(CultureInfo.InvariantCulture),
            };
            var sent = await email.SendAsync(new EmailMessage(link.RecipientEmail, link.RecipientName, request.Language, EmailKind.CredentialCode, data, SkipAutoBcc: true), ct);
            if (!sent.Success)
            {
                uow.CredentialOtp.Remove(otp);
                link.OtpSendCount--;
                await uow.SaveChangesAsync(ct);
                response.ServiceUnavailable(ErrorCode.CRED_EMAIL_FAILED);
                return response;
            }

            await activity.ChangedAsync(link);
            response.Ok(new CodeSent { SentAt = now, ExpiresAt = expires, ResendAfterSeconds = CredentialLimits.ResendAfterSeconds, CodeMinutes = rules.CodeMinutes });
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "SendCodeHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    private async Task<string> CompanyTimeAsync(DateTime utc, CancellationToken ct)
    {
        var company = await settings.GetAsync<Features.Settings.CompanySettings>(Features.Settings.SettingsKeys.Company, ct);
        var zone = TimeZoneInfo.TryFindSystemTimeZoneById(company.TimeZone, out var found) ? found : TimeZoneInfo.Utc;
        return TimeZoneInfo.ConvertTimeFromUtc(utc, zone).ToString("HH:mm, dd/MM/yyyy", CultureInfo.InvariantCulture);
    }
}

public class VerifyCodeHandler(IUnitOfWork uow, PublicLinkService links, ICredentialCrypto crypto, CredentialActivity activity, ILogger<VerifyCodeHandler> logger)
    : IRequestHandler<VerifyCodeCommand, BaseResponse<VerifyResult>>
{
    public async Task<BaseResponse<VerifyResult>> Handle(VerifyCodeCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<VerifyResult>();
        try
        {
            var link = await links.FindLiveAsync(request.Token, ct);
            if (link is null || link.AuthMode == CredentialAuthMode.None)
            {
                response.NotFound(ErrorCode.CRED_LINK_UNAVAILABLE);
                return response;
            }
            if (link.LockedAt is not null)
            {
                response.Locked(ErrorCode.CRED_LINK_LOCKED);
                return response;
            }

            var now = links.Now;
            var typed = (request.Code ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty).ToUpperInvariant();
            if (typed.Length is 0 or > 20)
            {
                response.BadRequest(ErrorCode.CRED_CODE_INVALID);
                return response;
            }

            CredentialOtp? otp = null;
            bool right;
            if (link.AuthMode == CredentialAuthMode.Passcode)
            {
                var expected = link.PasscodeHash ?? string.Empty;
                var passcode = typed.Length == 8 ? $"{typed[..4]}-{typed[4..]}" : typed;
                right = Same(expected, crypto.HashCode(link.Id, passcode));
            }
            else
            {
                otp = await uow.CredentialOtp.GetAll().Where(o => o.LinkId == link.Id && o.UsedAt == null).OrderByDescending(o => o.SentAt).FirstOrDefaultAsync(ct);
                if (otp is null || otp.ExpiresAt <= now)
                {
                    response.BadRequest(ErrorCode.CRED_CODE_EXPIRED);
                    return response;
                }
                right = Same(otp.CodeHash, crypto.HashCode(link.Id, typed));
            }

            var rules = await links.RulesAsync(ct);
            if (!right)
            {
                await RejectAsync(response, link, rules, ct);
                return response;
            }

            if (otp is not null)
            {
                otp.UsedAt = now;
            }
            link.FailedAttempts = 0;
            link.OtpSendCount = 0;
            activity.Add(link, CredentialEvents.CodeAccepted);
            var visit = await links.StartVisitAsync(link, ct);
            response.Ok(new VerifyResult { Visit = visit });
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.STALE_VERSION);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "VerifyCodeHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    private async Task RejectAsync(BaseResponse<VerifyResult> response, CredentialLink link, CredentialSettings rules, CancellationToken ct)
    {
        link.FailedAttempts++;
        var remaining = Math.Max(0, rules.LockAfter - link.FailedAttempts);
        activity.Add(link, CredentialEvents.CodeRejected, args: new Dictionary<string, string> { ["number"] = link.FailedAttempts.ToString(), ["max"] = rules.LockAfter.ToString() });
        if (remaining == 0)
        {
            link.LockedAt = links.Now;
            activity.Add(link, CredentialEvents.Locked);
        }
        await uow.SaveChangesAsync(ct);
        if (remaining == 0 && link.NotifyLocked)
        {
            await activity.NotifyOwnerAsync(link, NotificationTypes.CredentialLocked, ct);
        }
        await activity.ChangedAsync(link);

        if (remaining == 0)
        {
            response.Locked(ErrorCode.CRED_LINK_LOCKED);
        }
        else
        {
            response.BadRequest(ErrorCode.CRED_CODE_INVALID);
        }
        response.Data = new VerifyResult { Remaining = remaining };
    }

    private static bool Same(string left, string right)
    {
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));
    }
}

public class SubmitValuesHandler(IUnitOfWork uow, PublicLinkService links, CredentialContent content, CredentialActivity activity, ILogger<SubmitValuesHandler> logger)
    : IRequestHandler<SubmitValuesCommand, BaseResponse<SubmitReceipt>>
{
    public async Task<BaseResponse<SubmitReceipt>> Handle(SubmitValuesCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<SubmitReceipt>();
        try
        {
            var visit = await links.FindVisitAsync(request.Token, request.SessionToken, ct);
            if (visit is not { } found || found.Link.Kind != CredentialLinkKind.Request || found.Link.SubmittedAt is not null)
            {
                response.Unauthorized(ErrorCode.CRED_SESSION_EXPIRED);
                return response;
            }

            var (link, session) = found;
            var rules = await links.RulesAsync(ct);
            var fields = await uow.CredentialField.GetAll().AsNoTracking().Where(f => f.LinkId == link.Id).OrderBy(f => f.SortOrder).ToListAsync(ct);
            var (values, errors) = FieldRules.CheckValues(fields.Select(f => f.Spec).ToList(), request.Values ?? [], rules);
            if (errors.Count > 0)
            {
                response.BadRequest(ErrorCode.VALIDATION_FAILED).WithValidationErrors(errors);
                return response;
            }

            var now = links.Now;
            await using var transaction = await uow.BeginTransactionAsync(ct);
            link.SubmittedAt = now;
            link.PurgeAt = now.AddDays(rules.RetentionDays);
            link.ReferenceCode = Reference(now);
            session.EndedAt = now;
            activity.Add(link, CredentialEvents.Submitted, args: new Dictionary<string, string> { ["count"] = values.Count.ToString() });
            // Claims the link first, so a second send of the same form writes nothing.
            await uow.SaveChangesAsync(ct);
            foreach (var field in fields)
            {
                if (values.TryGetValue(field.Spec.Key, out var value))
                {
                    await content.StoreAsync(field, value, ct);
                }
            }
            await uow.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            if (link.NotifySubmitted)
            {
                await activity.NotifyOwnerAsync(link, NotificationTypes.CredentialSubmitted, ct);
            }
            await activity.ChangedAsync(link);
            response.Ok(new SubmitReceipt { ReceivedAt = now, ReferenceCode = link.ReferenceCode, Count = values.Count, RecipientName = link.RecipientName, OwnerNotified = link.NotifySubmitted });
        }
        catch (DbUpdateConcurrencyException)
        {
            response.Conflict(ErrorCode.CRED_LINK_UNAVAILABLE);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "SubmitValuesHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    private static string Reference(DateTime now)
    {
        const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var part = new string(Enumerable.Range(0, 4).Select(_ => alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)]).ToArray());
        return $"CR-{part}-{now:MMdd}";
    }
}

public class DownloadSharedFileHandler(IUnitOfWork uow, PublicLinkService links, CredentialContent content, CredentialActivity activity, ILogger<DownloadSharedFileHandler> logger)
    : IRequestHandler<DownloadSharedFileCommand, BaseResponse<PublicFile>>
{
    public async Task<BaseResponse<PublicFile>> Handle(DownloadSharedFileCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<PublicFile>();
        try
        {
            var visit = await links.FindVisitAsync(request.Token, request.SessionToken, ct);
            if (visit is not { } found || found.Link.Kind != CredentialLinkKind.Share)
            {
                response.Unauthorized(ErrorCode.CRED_SESSION_EXPIRED);
                return response;
            }

            var field = await uow.CredentialField.GetAll().AsNoTracking().Include(f => f.Value)
                .FirstOrDefaultAsync(f => f.Id == request.FieldId && f.LinkId == found.Link.Id, ct);
            var bytes = field?.Value is null ? null : await content.ReadFileAsync(field.Value, ct);
            if (bytes is null)
            {
                response.NotFound(ErrorCode.CRED_VALUE_GONE);
                return response;
            }

            activity.Add(found.Link, CredentialEvents.Downloaded, args: new Dictionary<string, string> { ["field"] = field!.Spec.Label });
            await uow.SaveChangesAsync(ct);
            response.Ok(new PublicFile { FileName = field.Value!.FileName!, FileBase64 = Convert.ToBase64String(bytes) });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "DownloadSharedFileHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class LeaveLinkHandler(IUnitOfWork uow, PublicLinkService links, CredentialContent content, CredentialActivity activity, ILogger<LeaveLinkHandler> logger)
    : IRequestHandler<LeaveLinkCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(LeaveLinkCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            var visit = await links.FindVisitAsync(request.Token, request.SessionToken, ct);
            if (visit is not { } found)
            {
                response.Ok();
                return response;
            }

            var (link, session) = found;
            var now = links.Now;
            session.EndedAt = now;
            await uow.SaveChangesAsync(ct);
            var others = await uow.CredentialSession.GetAll().AnyAsync(s => s.LinkId == link.Id && s.EndedAt == null && s.ExpiresAt > now, ct);
            if (link.Kind == CredentialLinkKind.Share && link.ViewsUsed >= link.MaxViews && !others)
            {
                activity.Add(link, CredentialEvents.Deleted);
                await content.DeleteAllAsync(link, ct);
                await activity.ChangedAsync(link);
            }
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "LeaveLinkHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
