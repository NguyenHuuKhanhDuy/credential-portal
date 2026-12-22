using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Portal.Infrastructure.Persistence;

/// <summary>Used only by `dotnet ef` (does not start the host). The connection string comes from the environment when set.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var cs = Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? "Host=localhost;Port=5440;Database=portal;Username=portal;Password=portal";
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(cs, n => n.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName).MigrationsHistoryTable(DatabaseSchema.MigrationsHistoryTable, DatabaseSchema.Name)).Options;
        return new AppDbContext(options);
    }
}
