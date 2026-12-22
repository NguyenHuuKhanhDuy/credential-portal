using System.Globalization;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Credentials.Services;
using Portal.Application.Features.Settings;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Links;

/// <summary>One value read by a signed-in person. A secret one needs their own two-factor code every time.</summary>
public record RevealValueCommand(CredentialLinkKind Kind, Guid Id, Guid FieldId, string? Code, bool Copy) : IRequest<BaseResponse<RevealedValue>>;

public class RevealedValue
{
    public string? Value { get; set; }

    /// <summary>The passphrase of an encrypted private key, when one was given.</summary>
    public string? Passphrase { get; set; }

    public string? FileName { get; set; }
    public string? FileBase64 { get; set; }

    /// <summary>The screen hides the value again after this many seconds.</summary>
    public int Seconds { get; set; }
}

public class RevealValueHandler(
    IUnitOfWork uow,
    LinkGate gate,
    CredentialContent content,
    CredentialActivity activity,
    ISettingsService settings,
    UserManager<AppUser> users,
    IDistributedCache cache,
    ICurrentUser current,
    ILogger<RevealValueHandler> logger) : IRequestHandler<RevealValueCommand, BaseResponse<RevealedValue>>
{
    public async Task<BaseResponse<RevealedValue>> Handle(RevealValueCommand request, CancellationToken ct)
    {
        var response = new BaseResponse<RevealedValue>();
        try
        {
            // Seeing a value that is not secret needs no more than seeing the link.
            var (visible, visibleError) = await gate.FindAsync(request.Kind, request.Id, CredentialAccess.ViewPermission(request.Kind), ct);
            if (visible is null)
            {
                LinkGate.Refuse(response, visibleError!.Value);
                return response;
            }

            var field = await uow.CredentialField.GetAll().AsNoTracking().Include(f => f.Value)
                .FirstOrDefaultAsync(f => f.Id == request.FieldId && f.LinkId == visible.Id, ct);
            if (field?.Value is null || visible.ContentDeletedAt is not null)
            {
                response.NotFound(ErrorCode.CRED_VALUE_GONE);
                return response;
            }

            var seconds = (await settings.GetAsync<CredentialSettings>(SettingsKeys.Credentials, ct)).RevealSeconds;
            if (field.Spec.Secret)
            {
                var (_, error) = await gate.FindAsync(request.Kind, request.Id, CredentialAccess.RevealPermission(request.Kind), ct);
                if (error is { } refused)
                {
                    LinkGate.Refuse(response, refused);
                    return response;
                }
                // While a revealed value is still on screen, copying it needs no second code; it is still logged.
                var grant = $"cred:reveal-grant:{current.UserId}:{field.Id}";
                var onScreen = request.Copy && string.IsNullOrEmpty(request.Code) && await cache.GetStringAsync(grant, ct) is not null;
                if (!onScreen)
                {
                    if (await CheckTwoFactorAsync(request.Code, ct) is { } problem)
                    {
                        response.BadRequest(problem);
                        return response;
                    }
                    var shownFor = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(seconds) };
                    await cache.SetStringAsync(grant, "1", shownFor, ct);
                }
            }

            var result = new RevealedValue();
            if (field.Value.FileKey is not null)
            {
                var bytes = await content.ReadFileAsync(field.Value, ct);
                result.FileName = field.Value.FileName;
                result.FileBase64 = bytes is null ? null : Convert.ToBase64String(bytes);
            }
            else
            {
                result.Value = await content.ReadTextAsync(field.Value, ct);
                result.Passphrase = await content.ReadPassphraseAsync(field.Value, ct);
            }
            if (result.Value is null && result.FileBase64 is null)
            {
                response.NotFound(ErrorCode.CRED_VALUE_GONE);
                return response;
            }
            result.Seconds = seconds;

            if (field.Spec.Secret)
            {
                var type = field.Value.FileKey is not null ? CredentialEvents.Downloaded : request.Copy ? CredentialEvents.Copied : CredentialEvents.Revealed;
                activity.Add(visible, type, current.DisplayName, new Dictionary<string, string> { ["field"] = field.Spec.Label });
                await uow.SaveChangesAsync(ct);
                await activity.AuditAsync(visible, AuditAction.Security, "credential_" + type, field.Spec.Label, ct);
                await activity.ChangedAsync(visible);
            }
            response.Ok(result);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "RevealValueHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    /// <summary>Null when the code is right. Several wrong codes stop revealing for a while.</summary>
    private async Task<ErrorCode?> CheckTwoFactorAsync(string? code, CancellationToken ct)
    {
        var user = current.UserId is { } id ? await users.FindByIdAsync(id.ToString()) : null;
        if (user is null || !user.TwoFactorEnabled)
        {
            return ErrorCode.CRED_REVEAL_2FA_REQUIRED;
        }

        var key = "cred:reveal-failures:" + user.Id;
        var failures = int.TryParse(await cache.GetStringAsync(key, ct), CultureInfo.InvariantCulture, out var stored) ? stored : 0;
        if (failures >= CredentialLimits.MaxRevealFailures)
        {
            return ErrorCode.CRED_REVEAL_BLOCKED;
        }

        var clean = (code ?? string.Empty).Replace(" ", string.Empty);
        if (clean.Length > 0 && await users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, clean))
        {
            await cache.RemoveAsync(key, ct);
            return null;
        }

        failures++;
        var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(CredentialLimits.RevealBlockMinutes) };
        await cache.SetStringAsync(key, failures.ToString(CultureInfo.InvariantCulture), options, ct);
        return failures >= CredentialLimits.MaxRevealFailures ? ErrorCode.CRED_REVEAL_BLOCKED : ErrorCode.CRED_REVEAL_2FA_INVALID;
    }
}
