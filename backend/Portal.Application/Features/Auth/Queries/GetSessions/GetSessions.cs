using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Auth.Queries.GetSessions;

public record GetSessionsQuery : IRequest<BaseResponse<List<SessionDto>>>;

public class SessionDto
{
    public Guid Id { get; set; }
    public string DeviceLabel { get; set; } = string.Empty;
    public string DeviceKind { get; set; } = "desktop";
    public string? IpAddress { get; set; }
    public string? Location { get; set; }
    public DateTime SignedInAt { get; set; }
    public DateTime LastActiveAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool Current { get; set; }
    public bool Remembered { get; set; }
}

public class GetSessionsHandler(IUnitOfWork uow, ICurrentUser current, ILogger<GetSessionsHandler> logger, TimeProvider time) : IRequestHandler<GetSessionsQuery, BaseResponse<List<SessionDto>>>
{
    public async Task<BaseResponse<List<SessionDto>>> Handle(GetSessionsQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<List<SessionDto>>();
        try
        {
            if (current.UserId is not { } uid)
            {
                response.Unauthorized(ErrorCode.UNAUTHORIZED);
                return response;
            }
            var now = time.GetUtcNow().UtcDateTime;
            // One session = one token family; the live token of the family is the representative row.
            var live = await uow.RefreshToken.GetAll().AsNoTracking().Where(t => t.UserId == uid && t.RevokedAt == null && t.ExpiresAt > now).ToListAsync(ct);
            var families = live.Select(l => l.FamilyId).ToList();
            var first = await uow.RefreshToken.GetAll().AsNoTracking().Where(t => t.UserId == uid && families.Contains(t.FamilyId) && t.ParentId == null)
                .ToDictionaryAsync(t => t.FamilyId, t => t.CreatedAt, ct);
            var items = live.Select(t => new SessionDto
            {
                Id = t.FamilyId,
                DeviceLabel = t.DeviceLabel ?? "Unknown",
                DeviceKind = t.DeviceKind ?? "desktop",
                IpAddress = t.IpAddress,
                Location = t.Location,
                SignedInAt = first.GetValueOrDefault(t.FamilyId, t.CreatedAt),
                LastActiveAt = t.CreatedAt,
                ExpiresAt = t.ExpiresAt,
                Current = current.SessionId == t.FamilyId,
                Remembered = t.RememberDevice,
            }).OrderByDescending(s => s.Current).ThenByDescending(s => s.LastActiveAt).ToList();
            response.Ok(items);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetSessionsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
