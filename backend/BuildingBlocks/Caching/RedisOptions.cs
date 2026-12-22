namespace BuildingBlocks.Caching;

public class RedisOptions
{
    public const string OptionName = "Redis";
    public string ConnectionString { get; set; } = "localhost:6379";
    public string InstanceName { get; set; } = "portal:";
}
