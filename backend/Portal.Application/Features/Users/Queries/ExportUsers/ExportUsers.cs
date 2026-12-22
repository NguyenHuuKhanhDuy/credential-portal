using System.Text;
using System.Text.Json.Serialization;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Common.Services;
using Portal.Application.Features.Users.Queries.ListUsers;
using Portal.Application.Options;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Users.Queries.ExportUsers;

/// <summary>Ids exports exactly the ticked people; without it the filter decides. The flags choose the column groups.</summary>
public record ExportUsersQuery(string? Search, UserStatus? Status, Guid? RoleId, Guid? DepartmentId, List<Guid>? Ids, bool IncludeRoles = true, bool IncludeSecurity = false, UserFilterExtra? More = null) : IRequest<BaseResponse<ExportOutcome>>;

public class CsvFile
{
    public string FileName { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
}

/// <summary>Either the file itself (small exports) or a note that it is being prepared in the background (large ones).</summary>
public class ExportOutcome
{
    [JsonIgnore] public CsvFile? File { get; set; }
    public bool Queued { get; set; }
    public int Rows { get; set; }
    public int EstimateSeconds { get; set; }
}

public static class Csv
{
    /// <summary>Escapes a CSV cell and blocks CSV injection (cells starting with = + - @ are prefixed with a single quote).</summary>
    public static string Cell(string? value)
    {
        var v = value ?? string.Empty;
        if (v.Length > 0 && "=+-@\t\r".Contains(v[0]))
        {
            v = "'" + v;
        }
        return "\"" + v.Replace("\"", "\"\"") + "\"";
    }

    public static byte[] Build(IEnumerable<string[]> rows)
    {
        return new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(string.Join("\r\n", rows.Select(r => string.Join(',', r.Select(Cell)))))).ToArray();
    }
}

public class ExportUsersHandler(ExportService exports, ICurrentUser current, IExportJobScheduler jobs, IAuditWriter audit, IOptions<JobsOptions> options, ILogger<ExportUsersHandler> logger) : IRequestHandler<ExportUsersQuery, BaseResponse<ExportOutcome>>
{
    public async Task<BaseResponse<ExportOutcome>> Handle(ExportUsersQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<ExportOutcome>();
        try
        {
            var actor = current.UserId ?? Guid.Empty;
            var filter = new UserExportFilter(request.Search, request.Status, request.RoleId, request.DepartmentId, request.Ids, request.IncludeRoles, request.IncludeSecurity, request.More);
            var count = await exports.CountUsersAsync(actor, filter, ct);
            if (count > exports.SyncRowLimit)
            {
                jobs.EnqueueUsers(actor, filter);
                var rate = Math.Max(1, options.Value.Export.RowsPerSecond);
                response.Ok(new ExportOutcome { Queued = true, Rows = count, EstimateSeconds = Math.Max(30, count / rate) });
                return response;
            }

            var file = await exports.BuildUsersAsync(actor, filter, ct);
            await audit.WriteAsync(AuditAction.Export, "User", null, "export_users", new { count = file.Rows }, ct: ct);
            response.Ok(new ExportOutcome { Rows = file.Rows, File = new CsvFile { FileName = file.FileName, Content = file.Content } });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "ExportUsersHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
