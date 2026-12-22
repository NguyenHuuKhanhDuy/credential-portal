namespace Portal.Domain.Common;

/// <summary>A record people edit. The version grows on every meaningful change, so a save made on old data can be refused.</summary>
public interface IVersioned
{
    int Version { get; set; }

    /// <summary>Who made the last change, shown to someone whose copy became old.</summary>
    string? VersionedBy { get; set; }

    DateTime? VersionedAt { get; set; }
}
