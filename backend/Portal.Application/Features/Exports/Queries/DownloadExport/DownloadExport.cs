using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Users.Queries.ExportUsers;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Exports.Queries.DownloadExport;

public record DownloadExportQuery(Guid Id) : IRequest<BaseResponse<CsvFile>>;

/// <summary>Gives a prepared export back to the person who asked for it, until the link expires.</summary>
public class DownloadExportHandler(IUnitOfWork uow, ICurrentUser current, ILogger<DownloadExportHandler> logger, TimeProvider time) : IRequestHandler<DownloadExportQuery, BaseResponse<CsvFile>>
{
    public async Task<BaseResponse<CsvFile>> Handle(DownloadExportQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<CsvFile>();
        try
        {
            var file = await uow.ExportFile.GetAll().AsNoTracking().FirstOrDefaultAsync(f => f.Id == request.Id && f.OwnerId == current.UserId, ct);
            if (file is null)
            {
                response.NotFound(ErrorCode.EXPORT_NOT_FOUND);
                return response;
            }
            if (file.ExpiresAt <= time.GetUtcNow().UtcDateTime)
            {
                response.NotFound(ErrorCode.EXPORT_EXPIRED);
                return response;
            }
            response.Ok(new CsvFile { FileName = file.FileName, Content = file.Content });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "DownloadExportHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
