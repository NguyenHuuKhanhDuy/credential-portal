using Microsoft.EntityFrameworkCore;
using Portal.Domain.Common;

namespace Portal.Application.Common;

/// <summary>Version of a record with who changed it last, for screens that warn about an old copy.</summary>
public record RecordStamp(int Version, string? By, DateTime? At);

public static class RecordVersion
{
    /// <summary>Refuses a save made on an older copy. A caller that sends no version is not checked.</summary>
    public static void Ensure(IVersioned record, int? expected)
    {
        if (expected is { } version && version != record.Version)
        {
            throw new DbUpdateConcurrencyException("The record was changed by someone else.");
        }
    }
}
