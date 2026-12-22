using Portal.Application.Common;
using BuildingBlocks.Extensions;
using BuildingBlocks.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Portal.Application.Common.Interfaces;
using Portal.Domain.Enums;

namespace Portal.Application.Features.Settings.GetSettings;

public record GetSettingsQuery : IRequest<BaseResponse<SettingsResponse>>;

public class RoleTwoFactorItem
{
    public Guid RoleId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Required { get; set; }

    /// <summary>System roles always require 2FA and cannot be switched off.</summary>
    public bool Locked { get; set; }
}

public class LanguageUsage
{
    public string Code { get; set; } = string.Empty;
    public int Users { get; set; }
}

public class SettingsResponse
{
    public CompanySettings Company { get; set; } = new();
    public SecuritySettings Security { get; set; } = new();
    public List<RoleTwoFactorItem> Roles { get; set; } = [];
    public MaintenanceSettings Maintenance { get; set; } = new();
    public List<LanguageUsage> Languages { get; set; } = [];
    public int ActiveUsers { get; set; }
    public RecordStamp CompanyStamp { get; set; } = new(0, null, null);
    public RecordStamp SecurityStamp { get; set; } = new(0, null, null);
    public RecordStamp MaintenanceStamp { get; set; } = new(0, null, null);
}

public class GetSettingsHandler(ISettingsService settings, IUnitOfWork uow, ILogger<GetSettingsHandler> logger) : IRequestHandler<GetSettingsQuery, BaseResponse<SettingsResponse>>
{
    public async Task<BaseResponse<SettingsResponse>> Handle(GetSettingsQuery request, CancellationToken ct)
    {
        var response = new BaseResponse<SettingsResponse>();
        try
        {
            var roles = await uow.Role.GetAll().AsNoTracking().OrderByDescending(r => r.IsSystem).ThenBy(r => r.Name)
                .Select(r => new RoleTwoFactorItem { RoleId = r.Id, Name = r.Name!, Required = r.RequiresTwoFactor || r.IsSystem, Locked = r.IsSystem })
                .ToListAsync(ct);
            var languages = await uow.User.GetAll().AsNoTracking().GroupBy(u => u.PreferredLanguage).Select(g => new LanguageUsage { Code = g.Key, Users = g.Count() }).ToListAsync(ct);

            response.Ok(new SettingsResponse
            {
                Company = await settings.GetAsync<CompanySettings>(SettingsKeys.Company, ct),
                Security = await settings.GetAsync<SecuritySettings>(SettingsKeys.Security, ct),
                Roles = roles,
                Maintenance = await settings.GetAsync<MaintenanceSettings>(SettingsKeys.Maintenance, ct),
                Languages = languages,
                CompanyStamp = await settings.GetStampAsync(SettingsKeys.Company, ct),
                SecurityStamp = await settings.GetStampAsync(SettingsKeys.Security, ct),
                MaintenanceStamp = await settings.GetStampAsync(SettingsKeys.Maintenance, ct),
                ActiveUsers = await uow.User.GetAll().CountAsync(u => u.Status == UserStatus.Active, ct),
            });
        }
        catch (Exception ex)
        {
            ex.LogError(logger, "GetSettingsHandler.Handle");
            response.InternalServerError(ErrorCode.EXH_ERR_001);
        }
        return response;
    }
}
