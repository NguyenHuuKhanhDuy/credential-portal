using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Settings;
using Portal.Application.Options;
using Portal.Domain.Enums;

namespace Portal.Application.Features.System.Queries.GetSystemStatus;

public record GetSystemStatusQuery : IRequest<BaseResponse<SystemStatusResponse>>;

public class SystemStatusResponse
{
    public bool InMaintenance { get; set; }
    public MaintenanceWindow? Maintenance { get; set; }

    /// <summary>Public branding shown on the sidebar, the staff header and the sign-in pages.</summary>
    public CompanyBrand Company { get; set; } = new();
}

public class CompanyBrand
{
    public string Name { get; set; } = string.Empty;
    public string? Logo { get; set; }
}

public class MaintenanceWindow
{
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string? Message { get; set; }
}

public class GetSystemStatusHandler(IOptions<MaintenanceOptions> options, ISettingsService settings, TimeProvider time, ILogger<GetSystemStatusHandler> logger)
    : IRequestHandler<GetSystemStatusQuery, BaseResponse<SystemStatusResponse>>
{
    public async Task<BaseResponse<SystemStatusResponse>> Handle(GetSystemStatusQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<SystemStatusResponse>();
        try
        {
            var config = await settings.GetAsync<MaintenanceSettings>(SettingsKeys.Maintenance, ct);
            if (config.StartsAt is null || config.EndsAt is null)
            {
                var fallback = options.Value;
                config = new MaintenanceSettings { StartsAt = fallback.StartsAt, EndsAt = fallback.EndsAt, Message = fallback.Message, NoticeHours = fallback.NoticeHours };
            }

            var company = await settings.GetAsync<CompanySettings>(SettingsKeys.Company, ct);
            var result = new SystemStatusResponse { Company = new CompanyBrand { Name = company.Name, Logo = company.Logo } };
            var now = time.GetUtcNow().UtcDateTime;
            if (MaintenanceRules.IsNoticeVisible(config, now))
            {
                var starts = DateTime.SpecifyKind(config.StartsAt!.Value, DateTimeKind.Utc);
                var ends = DateTime.SpecifyKind(config.EndsAt!.Value, DateTimeKind.Utc);
                result.Maintenance = new MaintenanceWindow { StartsAt = starts, EndsAt = ends, Message = config.Message };
                result.InMaintenance = now >= starts;
            }

            response.Ok(result);
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetSystemStatusHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }

        return response;
    }
}
