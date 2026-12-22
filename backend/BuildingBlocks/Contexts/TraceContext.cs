using System.Diagnostics;

namespace BuildingBlocks.Contexts;

public static class TraceContext
{
    private static readonly AsyncLocal<string?> Holder = new();

    public static string? TraceId
    {
        get => Holder.Value ?? Activity.Current?.TraceId.ToString();
        set => Holder.Value = value;
    }
}
