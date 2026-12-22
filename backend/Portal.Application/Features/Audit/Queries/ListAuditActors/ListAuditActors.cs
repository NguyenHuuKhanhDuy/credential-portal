using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Audit.Queries.ListAuditActors;

public record ListAuditActorsQuery : IRequest<BaseResponse<List<AuditActorDto>>>;

public class AuditActorDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class ListAuditActorsHandler(IUnitOfWork uow, ILogger<ListAuditActorsHandler> logger) : IRequestHandler<ListAuditActorsQuery, BaseResponse<List<AuditActorDto>>>
{
    public async Task<BaseResponse<List<AuditActorDto>>> Handle(ListAuditActorsQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<List<AuditActorDto>>();
        try
        {
            var rows = await uow.AuditLog.GetAll().AsNoTracking()
                .Where(a => a.ActorId != null)
                .GroupBy(a => a.ActorId!.Value)
                .Select(g => new AuditActorDto { Id = g.Key, Name = g.OrderByDescending(a => a.At).Select(a => a.ActorName).First() })
                .ToListAsync(ct);
            response.Ok(rows.OrderBy(a => a.Name).ToList());
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ListAuditActorsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
