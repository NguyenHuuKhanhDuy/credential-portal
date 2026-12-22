using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Features.Users.Queries.ExportUsers;
using Portal.Application.Options;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Audit.Queries.ExportAuditLogs;

public record ExportAuditLogsQuery(string? Search, Guid? ActorId, AuditAction? Action, string? EntityType, DateTime? From, DateTime? To) : IRequest<BaseResponse<ExportOutcome>>;

public class ExportAuditLogsHandler(ExportService exports, ICurrentUser current, IExportJobScheduler jobs, IAuditWriter audit, IOptions<JobsOptions> options, ILogger<ExportAuditLogsHandler> logger) : IRequestHandler<ExportAuditLogsQuery, BaseResponse<ExportOutcome>>
{
    public async Task<BaseResponse<ExportOutcome>> Handle(ExportAuditLogsQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<ExportOutcome>();
        try
        {
            var filter = new AuditExportFilter(request.Search, request.ActorId, request.Action, request.EntityType, request.From, request.To);
            var count = await exports.CountAuditAsync(filter, ct);
            if (count > exports.SyncRowLimit)
            {
                jobs.EnqueueAudit(current.UserId ?? Guid.Empty, filter);
                var rate = Math.Max(1, options.Value.Export.RowsPerSecond);
                response.Ok(new ExportOutcome { Queued = true, Rows = count, EstimateSeconds = Math.Max(30, count / rate) });
                return response;
            }

            var file = await exports.BuildAuditAsync(filter, ct);
            await audit.WriteAsync(AuditAction.Export, "AuditLog", null, "export_audit", new { count = file.Rows }, ct: ct);
            response.Ok(new ExportOutcome { Rows = file.Rows, File = new CsvFile { FileName = file.FileName, Content = file.Content } });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ExportAuditLogsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
