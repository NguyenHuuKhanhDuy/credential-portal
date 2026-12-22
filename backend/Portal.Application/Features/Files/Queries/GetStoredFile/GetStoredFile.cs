using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Files;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Files.Queries.GetStoredFile;

public record GetStoredFileQuery(string Key) : IRequest<BaseResponse<StoredFile>>;

public class GetStoredFileHandler(IFileStorage storage, ILogger<GetStoredFileHandler> logger) : IRequestHandler<GetStoredFileQuery, BaseResponse<StoredFile>>
{
    public async Task<BaseResponse<StoredFile>> Handle(GetStoredFileQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<StoredFile>();
        try
        {
            var file = FileKeys.IsPublic(request.Key) ? await storage.OpenAsync(request.Key, ct) : null;
            if (file is null)
            {
                response.NotFound();
                return response;
            }

            response.Ok(file);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetStoredFileHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
