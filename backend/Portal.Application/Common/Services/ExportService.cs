using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Portal.Application.Common.Interfaces;
using Portal.Application.Features.Audit.Queries.ListAuditLogs;
using Portal.Application.Features.Users.Queries.ExportUsers;
using Portal.Application.Features.Users.Queries.ListUsers;
using Portal.Application.Options;
using Portal.Application.Permissions;
using Portal.Domain.Enums;

namespace Portal.Application.Common.Services;

/// <summary>Which people to export. Ids narrows the export to the people the admin ticked; the flags add column groups.</summary>
public record UserExportFilter(string? Search, UserStatus? Status, Guid? RoleId, Guid? DepartmentId, List<Guid>? Ids, bool IncludeRoles = true, bool IncludeSecurity = false, UserFilterExtra? More = null);

public record AuditExportFilter(string? Search, Guid? ActorId, AuditAction? Action, string? EntityType, DateTime? From, DateTime? To);

public class ExportedCsv
{
    public string FileName { get; set; } = string.Empty;
    public byte[] Content { get; set; } = [];
    public int Rows { get; set; }
}

/// <summary>Builds the CSV files of the list exports. It takes the person explicitly so a background job can run it for them.</summary>
public class ExportService(IUnitOfWork uow, UserScope scope, IOptions<JobsOptions> options, TimeProvider time)
{
    public const int MaxRows = 50_000;

    public int SyncRowLimit
    {
        get { return options.Value.Export.SyncRowLimit; }
    }

    private async Task<IQueryable<Domain.Entities.AppUser>> UsersAsync(Guid actorId, UserExportFilter filter, CancellationToken ct)
    {
        var q = await scope.ApplyAsync(uow.User.GetAll().AsNoTracking(), Perms.UsersView, actorId, ct);
        var path = await ListUsersHandler.DepartmentPathAsync(uow, filter.DepartmentId, filter.More, ct);
        q = ListUsersHandler.Filter(q, filter.Search, filter.Status, filter.RoleId, filter.DepartmentId, uow.UserRoles, time.GetUtcNow().UtcDateTime, filter.More, path);
        if (filter.Ids is { Count: > 0 })
        {
            var ids = filter.Ids;
            q = q.Where(u => ids.Contains(u.Id));
        }
        return q;
    }

    public async Task<int> CountUsersAsync(Guid actorId, UserExportFilter filter, CancellationToken ct)
    {
        var q = await UsersAsync(actorId, filter, ct);
        return await q.CountAsync(ct);
    }

    public async Task<ExportedCsv> BuildUsersAsync(Guid actorId, UserExportFilter filter, CancellationToken ct)
    {
        var q = await UsersAsync(actorId, filter, ct);
        var rows = await q.OrderBy(u => u.FullName).Take(MaxRows)
            .Select(u => new { u.Id, u.FullName, u.Email, u.PhoneNumber, u.JobTitle, Department = u.Department != null ? u.Department.Name : null, u.Status, u.TwoFactorEnabled, u.LastActiveAt })
            .ToListAsync(ct);

        var byUser = new Dictionary<Guid, string>();
        if (filter.IncludeRoles)
        {
            var ids = rows.Select(r => r.Id).ToList();
            var roles = await (from ur in uow.UserRoles join r in uow.Role.GetAll() on ur.RoleId equals r.Id where ids.Contains(ur.UserId) select new { ur.UserId, r.Name }).ToListAsync(ct);
            byUser = roles.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => string.Join("; ", g.Select(x => x.Name)));
        }

        var header = new List<string> { "Họ tên", "Email", "Số điện thoại", "Chức danh" };
        if (filter.IncludeRoles)
        {
            header.Add("Phòng ban");
            header.Add("Vai trò");
        }
        if (filter.IncludeSecurity)
        {
            header.Add("Trạng thái");
            header.Add("Xác thực 2 lớp");
            header.Add("Hoạt động gần nhất (UTC)");
        }

        var lines = new List<string[]> { header.ToArray() };
        foreach (var r in rows)
        {
            var cells = new List<string> { r.FullName, r.Email ?? "", r.PhoneNumber ?? "", r.JobTitle ?? "" };
            if (filter.IncludeRoles)
            {
                cells.Add(r.Department ?? "");
                cells.Add(byUser.GetValueOrDefault(r.Id, ""));
            }
            if (filter.IncludeSecurity)
            {
                cells.Add(r.Status.ToString());
                cells.Add(r.TwoFactorEnabled ? "Bật" : "Tắt");
                cells.Add(r.LastActiveAt?.ToString("yyyy-MM-dd HH:mm") ?? "");
            }
            lines.Add(cells.ToArray());
        }
        return new ExportedCsv { FileName = $"users-{time.GetUtcNow().UtcDateTime:yyyyMMdd-HHmm}.csv", Content = Csv.Build(lines), Rows = rows.Count };
    }

    private IQueryable<Domain.Entities.AuditLog> Audit(AuditExportFilter f)
    {
        return AuditQuery.Filter(uow.AuditLog.GetAll().AsNoTracking(), f.Search, f.ActorId, f.Action, f.EntityType, f.From, f.To);
    }

    public async Task<int> CountAuditAsync(AuditExportFilter filter, CancellationToken ct)
    {
        return await Audit(filter).CountAsync(ct);
    }

    public async Task<ExportedCsv> BuildAuditAsync(AuditExportFilter filter, CancellationToken ct)
    {
        var rows = await Audit(filter).OrderByDescending(a => a.At).Take(MaxRows).ToListAsync(ct);
        var lines = new List<string[]> { new[] { "Thời gian (UTC)", "Người thực hiện", "Hành động", "Đối tượng", "Mã đối tượng", "Tóm tắt", "Mã sự cố", "IP" } };
        lines.AddRange(rows.Select(a => new[] { a.At.ToString("yyyy-MM-dd HH:mm:ss"), a.ActorName, a.Action.ToString(), a.EntityType, a.EntityId ?? "", a.Summary ?? "", a.TraceId ?? "", a.IpAddress ?? "" }));
        return new ExportedCsv { FileName = $"audit-{time.GetUtcNow().UtcDateTime:yyyyMMdd-HHmm}.csv", Content = Csv.Build(lines), Rows = rows.Count };
    }
}
