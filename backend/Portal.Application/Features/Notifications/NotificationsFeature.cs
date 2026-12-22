using System.Text.Json;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Entities;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Notifications;

public class NotificationDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public Dictionary<string, string> Args { get; set; } = [];
    public string? Path { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool Read { get; set; }
}

public class NotificationListResponse
{
    public List<NotificationDto> Items { get; set; } = [];
    public int UnreadCount { get; set; }
    public long Total { get; set; }
    public int Page { get; set; }
    public int Limit { get; set; }
}

public class NotificationPreferenceDto
{
    public string Type { get; set; } = string.Empty;
    public bool Mandatory { get; set; }
    public bool InApp { get; set; }
    public bool Email { get; set; }
}

public record ListNotificationsQuery(int Page, int Limit, bool UnreadOnly) : IRequest<BaseResponse<NotificationListResponse>>;
public record MarkNotificationReadCommand(Guid Id) : IRequest<BaseResponse>;
public record MarkAllNotificationsReadCommand : IRequest<BaseResponse>;
public record GetNotificationPreferencesQuery : IRequest<BaseResponse<List<NotificationPreferenceDto>>>;
public record UpdateNotificationPreferencesCommand(List<NotificationPreferenceInput> Items) : IRequest<BaseResponse>;
public record NotificationPreferenceInput(string Type, bool InApp, bool Email);

public class UpdateNotificationPreferencesValidator : AbstractValidator<UpdateNotificationPreferencesCommand>
{
    public UpdateNotificationPreferencesValidator()
    {
        RuleFor(x => x.Items).NotNull().WithMessage(ErrorCode.FIELD_REQUIRED.ToString());
        RuleForEach(x => x.Items).Must(i => NotificationTypes.Find(i.Type) is { Configurable: true }).WithMessage(ErrorCode.FIELD_INVALID.ToString());
    }
}

public class ListNotificationsHandler(IUnitOfWork uow, ICurrentUser current, ILogger<ListNotificationsHandler> logger) : IRequestHandler<ListNotificationsQuery, BaseResponse<NotificationListResponse>>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<BaseResponse<NotificationListResponse>> Handle(ListNotificationsQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<NotificationListResponse>();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var mine = uow.Notification.GetAll().AsNoTracking().Where(n => n.UserId == uid && n.InApp);
            var unread = await mine.CountAsync(n => n.ReadAt == null, ct);
            var filtered = request.UnreadOnly ? mine.Where(n => n.ReadAt == null) : mine;
            var total = await filtered.LongCountAsync(ct);
            var limit = Math.Clamp(request.Limit, 1, 100);
            var page = Math.Max(request.Page, 1);
            var rows = await filtered.OrderByDescending(n => n.CreatedAt).Skip((page - 1) * limit).Take(limit).ToListAsync(ct);

            response.Ok(new NotificationListResponse
            {
                Items = rows.Select(n => new NotificationDto
                {
                    Id = n.Id,
                    Type = n.Type,
                    Args = JsonSerializer.Deserialize<Dictionary<string, string>>(n.ArgsJson, Json) ?? [],
                    Path = n.Path,
                    CreatedAt = n.CreatedAt,
                    Read = n.ReadAt != null,
                }).ToList(),
                UnreadCount = unread,
                Total = total,
                Page = page,
                Limit = limit,
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ListNotificationsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class MarkNotificationReadHandler(IUnitOfWork uow, ICurrentUser current, ILogger<MarkNotificationReadHandler> logger, TimeProvider time) : IRequestHandler<MarkNotificationReadCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(MarkNotificationReadCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var row = await uow.Notification.GetAll().FirstOrDefaultAsync(n => n.Id == request.Id && n.UserId == uid, ct);
            if (row is null)
            {
                response.NotFound(ErrorCode.NOT_FOUND);
                return response;
            }
            if (row.ReadAt is null)
            {
                row.ReadAt = time.GetUtcNow().UtcDateTime;
                await uow.SaveChangesAsync(ct);
            }
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "MarkNotificationReadHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class MarkAllNotificationsReadHandler(IUnitOfWork uow, ICurrentUser current, ILogger<MarkAllNotificationsReadHandler> logger, TimeProvider time) : IRequestHandler<MarkAllNotificationsReadCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(MarkAllNotificationsReadCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var rows = await uow.Notification.GetAll().Where(n => n.UserId == uid && n.ReadAt == null).ToListAsync(ct);
            var now = time.GetUtcNow().UtcDateTime;
            foreach (var row in rows)
            {
                row.ReadAt = now;
            }
            await uow.SaveChangesAsync(ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "MarkAllNotificationsReadHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class GetNotificationPreferencesHandler(IUnitOfWork uow, ICurrentUser current, IPermissionService permissions, ILogger<GetNotificationPreferencesHandler> logger)
    : IRequestHandler<GetNotificationPreferencesQuery, BaseResponse<List<NotificationPreferenceDto>>>
{
    public async Task<BaseResponse<List<NotificationPreferenceDto>>> Handle(GetNotificationPreferencesQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<List<NotificationPreferenceDto>>();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var effective = await permissions.GetAsync(uid, ct);
            var saved = await uow.NotificationPreference.GetAll().AsNoTracking().Where(p => p.UserId == uid).ToListAsync(ct);
            var items = new List<NotificationPreferenceDto>();
            foreach (var type in NotificationTypes.All)
            {
                if (!type.Configurable && !type.Mandatory)
                {
                    continue;
                }
                if (type.Permission is not null && !effective.Codes.Contains(type.Permission))
                {
                    continue;
                }

                var row = saved.FirstOrDefault(p => p.Type == type.Type);
                items.Add(new NotificationPreferenceDto
                {
                    Type = type.Type,
                    Mandatory = type.Mandatory,
                    InApp = type.Mandatory || (row?.InApp ?? type.DefaultInApp),
                    Email = type.Mandatory || (row?.Email ?? type.DefaultEmail),
                });
            }
            response.Ok(items);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetNotificationPreferencesHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}

public class UpdateNotificationPreferencesHandler(IUnitOfWork uow, ICurrentUser current, IPermissionService permissions, ILogger<UpdateNotificationPreferencesHandler> logger)
    : IRequestHandler<UpdateNotificationPreferencesCommand, BaseResponse>
{
    public async Task<BaseResponse> Handle(UpdateNotificationPreferencesCommand request, CancellationToken ct)
    {
        var response = new BaseResponse();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }

            var effective = await permissions.GetAsync(uid, ct);
            var saved = await uow.NotificationPreference.GetAll().Where(p => p.UserId == uid).ToListAsync(ct);
            foreach (var input in request.Items)
            {
                var definition = NotificationTypes.Find(input.Type);
                if (definition is null || definition.Mandatory || (definition.Permission is not null && !effective.Codes.Contains(definition.Permission)))
                {
                    continue;
                }

                var row = saved.FirstOrDefault(p => p.Type == input.Type);
                if (row is null)
                {
                    uow.NotificationPreference.Add(new NotificationPreference { UserId = uid, Type = input.Type, InApp = input.InApp, Email = input.Email });
                    continue;
                }
                row.InApp = input.InApp;
                row.Email = input.Email;
            }
            await uow.SaveChangesAsync(ct);
            response.Ok();
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "UpdateNotificationPreferencesHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
