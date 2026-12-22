using System.Text.Json;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Extensions;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Credentials.Services;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Credentials.Links;

public record ListLinksQuery(CredentialLinkKind Kind, string? Filter, string? Search, Guid? CreatorId, int Page, int Limit) : IRequest<BasePagingResponse<LinkListItem>>;

public record GetLinkCountsQuery(CredentialLinkKind Kind) : IRequest<BaseResponse<LinkCounts>>;

public record GetLinkQuery(CredentialLinkKind Kind, Guid Id) : IRequest<BaseResponse<LinkDetail>>;

/// <summary>The partner address again, for "copy link".</summary>
public record GetLinkAddressQuery(CredentialLinkKind Kind, Guid Id) : IRequest<BaseResponse<CreatedLink>>;

public class ListLinksHandler(CredentialAccess access, ICurrentUser current, TimeProvider time, ILogger<ListLinksHandler> logger)
    : IRequestHandler<ListLinksQuery, BasePagingResponse<LinkListItem>>
{
    public async Task<BasePagingResponse<LinkListItem>> Handle(ListLinksQuery request, CancellationToken ct)
    {
        var response = new BasePagingResponse<LinkListItem>();
        try
        {
            var now = time.GetUtcNow().UtcDateTime;
            var query = await access.QueryAsync(request.Kind, CredentialAccess.ViewPermission(request.Kind), current.UserId, ct);
            if (!string.IsNullOrEmpty(request.Filter))
            {
                query = query.Where(request.Kind == CredentialLinkKind.Request
                    ? CredentialStatus.RequestFilter(request.Filter, now)
                    : CredentialStatus.ShareFilter(request.Filter, now));
            }
            if (request.CreatorId is { } creator)
            {
                query = query.Where(l => l.CreatedById == creator);
            }
            var search = request.Search?.Trim().ToLower();
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(l => l.Title.ToLower().Contains(search) || l.RecipientEmail.ToLower().Contains(search));
            }

            var page = Math.Max(1, request.Page);
            var limit = Math.Clamp(request.Limit, 1, 100);
            var data = await query.Include(l => l.CreatedBy).OrderByDescending(l => l.CreatedAt).ToListAsPageAsync(page, limit, ct);

            var managePermission = CredentialAccess.ManagePermission(request.Kind);
            var ids = data.Data.Select(l => l.Id).ToList();
            var manageable = await (await access.QueryAsync(request.Kind, managePermission, current.UserId, ct))
                .Where(l => ids.Contains(l.Id)).Select(l => l.Id).ToListAsync(ct);

            var items = data.Data.Select(l => LinkMapping.Fill(new LinkListItem(), l, now, manageable.Contains(l.Id))).ToList();
            response.WithPaging(data.Paging!).Ok(items);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ListLinksHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class GetLinkCountsHandler(CredentialAccess access, ICurrentUser current, TimeProvider time, ILogger<GetLinkCountsHandler> logger)
    : IRequestHandler<GetLinkCountsQuery, BaseResponse<LinkCounts>>
{
    public async Task<BaseResponse<LinkCounts>> Handle(GetLinkCountsQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<LinkCounts>();
        try
        {
            var now = time.GetUtcNow().UtcDateTime;
            var query = (await access.QueryAsync(request.Kind, CredentialAccess.ViewPermission(request.Kind), current.UserId, ct)).AsNoTracking();
            var isRequest = request.Kind == CredentialLinkKind.Request;
            var counts = new LinkCounts
            {
                All = await query.CountAsync(ct),
                Open = await query.Where(isRequest ? CredentialStatus.RequestFilter("waiting", now) : CredentialStatus.ShareFilter("active", now)).CountAsync(ct),
                Received = isRequest ? await query.Where(CredentialStatus.RequestFilter("received", now)).CountAsync(ct) : 0,
                Closed = await query.Where(isRequest ? CredentialStatus.RequestFilter("closed", now) : CredentialStatus.ShareFilter("closed", now)).CountAsync(ct),
                Creators = await query.Select(l => new { l.CreatedById, Name = l.CreatedBy!.FullName }).Distinct()
                    .OrderBy(x => x.Name).Select(x => new LinkCreator { Id = x.CreatedById, Name = x.Name }).ToListAsync(ct),
            };
            response.Ok(counts);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetLinkCountsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class GetLinkHandler(IUnitOfWork uow, CredentialAccess access, ICurrentUser current, IPermissionService permissions, TimeProvider time, ILogger<GetLinkHandler> logger)
    : IRequestHandler<GetLinkQuery, BaseResponse<LinkDetail>>
{
    public async Task<BaseResponse<LinkDetail>> Handle(GetLinkQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<LinkDetail>();
        try
        {
            var query = await access.QueryAsync(request.Kind, CredentialAccess.ViewPermission(request.Kind), current.UserId, ct);
            var link = await query.AsNoTracking().Include(l => l.CreatedBy).Include(l => l.Fields).ThenInclude(f => f.Value)
                .FirstOrDefaultAsync(l => l.Id == request.Id, ct);
            if (link is null)
            {
                response.NotFound(ErrorCode.CRED_LINK_NOT_FOUND);
                return response;
            }

            var canManage = await CanAsync(link, CredentialAccess.ManagePermission(link.Kind), ct);
            var detail = LinkMapping.Fill(new LinkDetail(), link, time.GetUtcNow().UtcDateTime, canManage);
            detail.CanReveal = await CanAsync(link, CredentialAccess.RevealPermission(link.Kind), ct);
            detail.Message = link.Message;
            detail.FirstOpenedAt = link.FirstOpenedAt;
            detail.SubmittedAt = link.SubmittedAt;
            detail.PurgeAt = link.PurgeAt;
            detail.ContentDeletedAt = link.ContentDeletedAt;
            detail.LockedAt = link.LockedAt;
            detail.FailedAttempts = link.FailedAttempts;
            detail.RevokeReason = link.RevokeReason;
            detail.ReferenceCode = link.ReferenceCode;
            detail.Notify = new LinkNotify { Opened = link.NotifyOpened, Submitted = link.NotifySubmitted, Viewed = link.NotifyViewed, UsedUp = link.NotifyUsedUp, Locked = link.NotifyLocked };
            detail.Fields = link.Fields.OrderBy(f => f.SortOrder).Select(LinkMapping.Field).ToList();
            detail.Views = await uow.CredentialView.GetAll().AsNoTracking().Where(v => v.LinkId == link.Id).OrderBy(v => v.Number)
                .Select(v => new LinkViewDto { Number = v.Number, At = v.At, IpAddress = v.IpAddress, Device = v.Device }).ToListAsync(ct);
            var events = await uow.CredentialEvent.GetAll().AsNoTracking().Where(e => e.LinkId == link.Id).OrderByDescending(e => e.At).Take(100).ToListAsync(ct);
            detail.Events = events.Select(LinkMapping.Event).ToList();
            response.Ok(detail);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetLinkHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }

    private async Task<bool> CanAsync(CredentialLink link, string permission, CancellationToken ct)
    {
        if (current.UserId is not { } userId || !await permissions.HasAsync(userId, permission, ct))
        {
            return false;
        }
        return await access.AllowsAsync(link, permission, userId, ct);
    }
}

public class GetLinkAddressHandler(CredentialAccess access, LinkAddress address, ICurrentUser current, TimeProvider time, ILogger<GetLinkAddressHandler> logger)
    : IRequestHandler<GetLinkAddressQuery, BaseResponse<CreatedLink>>
{
    public async Task<BaseResponse<CreatedLink>> Handle(GetLinkAddressQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<CreatedLink>();
        try
        {
            var query = await access.QueryAsync(request.Kind, CredentialAccess.ViewPermission(request.Kind), current.UserId, ct);
            var link = await query.AsNoTracking().FirstOrDefaultAsync(l => l.Id == request.Id, ct);
            if (link is null)
            {
                response.NotFound(ErrorCode.CRED_LINK_NOT_FOUND);
                return response;
            }
            if (!CredentialStatus.IsLive(link, time.GetUtcNow().UtcDateTime))
            {
                response.Conflict(ErrorCode.CRED_ACTION_NOT_ALLOWED);
                return response;
            }
            response.Ok(new CreatedLink { Id = link.Id, Url = address.Of(link), ExpiresAt = link.ExpiresAt });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetLinkAddressHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

internal static class LinkMapping
{
    public static T Fill<T>(T item, CredentialLink link, DateTime now, bool canManage) where T : LinkListItem
    {
        item.Id = link.Id;
        item.Title = link.Title;
        item.RecipientName = link.RecipientName;
        item.RecipientEmail = link.RecipientEmail;
        item.CreatedById = link.CreatedById;
        item.CreatedByName = link.CreatedBy?.FullName ?? string.Empty;
        item.CreatedByAvatar = link.CreatedBy?.AvatarUrl;
        item.Status = CredentialStatus.Of(link, now);
        item.AuthMode = link.AuthMode;
        item.CreatedAt = link.CreatedAt;
        item.ExpiresAt = link.ExpiresAt;
        item.RevokedAt = link.RevokedAt;
        item.ClosedAt = ClosedAt(link, now);
        item.MaxViews = link.MaxViews;
        item.ViewsUsed = link.ViewsUsed;
        item.ContentDeleted = link.ContentDeletedAt is not null;
        item.CanManage = canManage;
        return item;
    }

    private static DateTime? ClosedAt(CredentialLink link, DateTime now)
    {
        if (CredentialStatus.IsLive(link, now))
        {
            return null;
        }
        if (link.RevokedAt is not null)
        {
            return link.RevokedAt;
        }
        if (link.SubmittedAt is not null)
        {
            return link.SubmittedAt;
        }
        return link.ContentDeletedAt is not null && link.ContentDeletedAt < link.ExpiresAt ? link.ContentDeletedAt : link.ExpiresAt;
    }

    public static LinkFieldDto Field(CredentialField field)
    {
        var value = field.Value;
        return new LinkFieldDto
        {
            Id = field.Id,
            Spec = field.Spec,
            HasValue = value is not null,
            Value = field.Spec.Secret || value is null ? null : CredentialContent.StoredText(value),
            FileName = value?.FileName,
            FileSize = value?.FileSize,
            Fingerprint = value?.Fingerprint,
            KeyInfo = value?.KeyInfo,
        };
    }

    public static LinkEventDto Event(CredentialEvent item)
    {
        return new LinkEventDto
        {
            Id = item.Id,
            At = item.At,
            Type = item.Type,
            ActorName = item.ActorName,
            Args = item.Args is null ? [] : JsonSerializer.Deserialize<Dictionary<string, string>>(item.Args) ?? [],
            IpAddress = item.IpAddress,
            Device = item.Device,
        };
    }
}
