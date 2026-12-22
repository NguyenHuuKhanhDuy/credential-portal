namespace Portal.Infrastructure.Persistence;

/// <summary>All portal tables live in this PostgreSQL schema so the database can be shared with other services.</summary>
public static class DatabaseSchema
{
    public const string Name = "portal";
    public const string MigrationsHistoryTable = "__EFMigrationsHistory";
}
