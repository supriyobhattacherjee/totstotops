namespace TotsToTops.Domain.Common;

using TotsToTops.Domain.Enums;

/// <summary>Base type for all persisted entities: identity, auditing, lifecycle status.</summary>
public abstract class AuditableEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public EntityStatus Status { get; set; } = EntityStatus.Draft;
}
